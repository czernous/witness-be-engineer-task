using Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Persistence.Data;
using Persistence.Interfaces;
using Persistence.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Persistence;

/// <summary>
/// SQLite-backed cache implementation using Entity Framework Core.
/// Enables shared state between API and Azure Function processes.
/// </summary>
public sealed class SqliteLeaseCache : ILeaseCache
{
    private readonly IDbContextFactory<LeaseCacheDbContext> _contextFactory;
    private readonly ILogger<SqliteLeaseCache> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    private static bool _databaseInitialized = false;
    private static readonly object _initLock = new();

    public SqliteLeaseCache(
        IDbContextFactory<LeaseCacheDbContext> contextFactory,
        ILogger<SqliteLeaseCache> logger)
    {
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Initialize database on first construction (thread-safe)
        if (!_databaseInitialized)
        {
            lock (_initLock)
            {
                if (!_databaseInitialized)
                {
                    InitializeDatabase();
                    _databaseInitialized = true;
                }
            }
        }
    }

    private void InitializeDatabase()
    {
        try
        {
            using var context = _contextFactory.CreateDbContext();
            context.Database.EnsureCreated();

            // Enable Write-Ahead Logging for better concurrent write performance
            context.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
            context.Database.ExecuteSqlRaw("PRAGMA busy_timeout=5000;");

            _logger.LogInformation("Database initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize database");
            throw;
        }
    }

    /// <inheritdoc />
    public CacheEntry? Get(string titleNumber)
    {
        using var context = _contextFactory.CreateDbContext();
        var entry = context.CacheEntries.Find(titleNumber);
        return entry;
    }

    /// <inheritdoc />
    public bool TryStartProcessing(string titleNumber)
    {
        try
        {
            using var context = _contextFactory.CreateDbContext();

            var existing = context.CacheEntries.Find(titleNumber);
            if (existing is not null)
            {
                // Allow retry if previously failed, otherwise don't restart
                if (existing.Status == ProcessingStatus.Failed)
                {
                    _logger.LogInformation("Retrying previously failed title: {TitleNumber}", titleNumber);
                    existing.Status = ProcessingStatus.Processing;
                    existing.ErrorMessage = null;
                    existing.UpdatedAt = DateTime.UtcNow;
                    context.SaveChanges();
                    return true;
                }

                // Already processing or completed - don't restart
                return false;
            }

            var entry = new CacheEntry
            {
                TitleNumber = titleNumber,
                Status = ProcessingStatus.Processing,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            context.CacheEntries.Add(entry);
            context.SaveChanges();

            _logger.LogInformation("Started processing for title: {TitleNumber}", titleNumber);
            return true;
        }
        catch (DbUpdateException)
        {
            // Race condition - another process started processing
            _logger.LogWarning("Failed to start processing for title: {TitleNumber} (race condition)", titleNumber);
            return false;
        }
    }

    /// <inheritdoc />
    public void SetCompleted(string titleNumber, ScheduleNoticeOfLease data)
    {
        // SQLite handles concurrent writes with automatic retries (busy timeout)
        // EF Core will serialize writes and retry on lock contention
        using var context = _contextFactory.CreateDbContext();

        var entry = context.CacheEntries.Find(titleNumber);

        if (entry is null)
        {
            entry = new CacheEntry
            {
                TitleNumber = titleNumber,
                CreatedAt = DateTime.UtcNow
            };
            context.CacheEntries.Add(entry);
        }

        entry.Status = ProcessingStatus.Completed;
        entry.DataJson = JsonSerializer.Serialize(data, JsonOptions);
        entry.ErrorMessage = null;
        entry.UpdatedAt = DateTime.UtcNow;

        context.SaveChanges();

        _logger.LogInformation("Set completed status for title: {TitleNumber}", titleNumber);
    }

    /// <inheritdoc />
    public void SetFailed(string titleNumber, string errorMessage)
    {
        using var context = _contextFactory.CreateDbContext();

        var entry = context.CacheEntries.Find(titleNumber);

        if (entry is null)
        {
            entry = new CacheEntry
            {
                TitleNumber = titleNumber,
                CreatedAt = DateTime.UtcNow
            };
            context.CacheEntries.Add(entry);
        }

        entry.Status = ProcessingStatus.Failed;
        entry.ErrorMessage = errorMessage;
        entry.UpdatedAt = DateTime.UtcNow;

        context.SaveChanges();

        _logger.LogWarning("Set failed status for title: {TitleNumber}", titleNumber);
    }

    /// <inheritdoc />
    public IEnumerable<ScheduleNoticeOfLease> GetAllCompleted()
    {
        using var context = _contextFactory.CreateDbContext();

        var completedEntries = context.CacheEntries
            .Where(e => e.Status == ProcessingStatus.Completed && e.DataJson != null)
            .AsNoTracking()
            .ToList();

        return completedEntries
            .Select(e => JsonSerializer.Deserialize<ScheduleNoticeOfLease>(e.DataJson!, JsonOptions))
            .Where(e => e is not null)
            .Cast<ScheduleNoticeOfLease>();
    }

    /// <inheritdoc />
    public bool IsProcessing(string titleNumber)
    {
        var entry = Get(titleNumber);
        return entry?.Status == ProcessingStatus.Processing;
    }

    /// <inheritdoc />
    public bool IsCompleted(string titleNumber)
    {
        var entry = Get(titleNumber);
        return entry?.Status == ProcessingStatus.Completed;
    }

    /// <inheritdoc />
    public bool TryGetCompleted(string titleNumber, out ScheduleNoticeOfLease? data)
    {
        using var context = _contextFactory.CreateDbContext();

        var entry = context.CacheEntries
            .AsNoTracking()
            .FirstOrDefault(e => e.TitleNumber == titleNumber);

        if (entry?.Status == ProcessingStatus.Completed && entry.DataJson is not null)
        {
            data = JsonSerializer.Deserialize<ScheduleNoticeOfLease>(entry.DataJson, JsonOptions);
            return data is not null;
        }

        data = null;
        return false;
    }

    /// <inheritdoc />
    public void SetBulkCompleted(IEnumerable<ScheduleNoticeOfLease> results)
    {
        using var context = _contextFactory.CreateDbContext();

        var now = DateTime.UtcNow;

        foreach (var result in results)
        {
            var entry = context.CacheEntries.Find(result.LesseesTitle);

            if (entry is null)
            {
                entry = new CacheEntry
                {
                    TitleNumber = result.LesseesTitle,
                    CreatedAt = now
                };
                context.CacheEntries.Add(entry);
            }

            entry.Status = ProcessingStatus.Completed;
            entry.DataJson = JsonSerializer.Serialize(result, JsonOptions);
            entry.ErrorMessage = null;
            entry.UpdatedAt = now;
        }

        context.SaveChanges();

        _logger.LogInformation("Bulk completed {Count} entries", results.Count());
    }

    /// <inheritdoc />
    public void MarkProcessingComplete()
    {
        using var context = _contextFactory.CreateDbContext();

        var marker = context.CacheEntries.Find("__PROCESSING_COMPLETE__");

        if (marker is null)
        {
            marker = new CacheEntry
            {
                TitleNumber = "__PROCESSING_COMPLETE__",
                Status = ProcessingStatus.Completed,
                CreatedAt = DateTime.UtcNow
            };
            context.CacheEntries.Add(marker);
        }

        marker.UpdatedAt = DateTime.UtcNow;
        context.SaveChanges();

        _logger.LogInformation("Marked processing complete at {Time}", marker.UpdatedAt);
    }

    /// <inheritdoc />
    public DateTime? GetLastProcessingCompleteTime()
    {
        using var context = _contextFactory.CreateDbContext();
        var marker = context.CacheEntries.Find("__PROCESSING_COMPLETE__");
        return marker?.UpdatedAt;
    }
}
