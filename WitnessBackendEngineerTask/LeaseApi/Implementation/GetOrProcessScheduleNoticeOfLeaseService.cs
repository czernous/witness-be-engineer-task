using Contracts;
using Infrastructure.Interfaces;
using LeaseApi.Interfaces;
using LeaseApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Persistence.Interfaces;
using Persistence.Models;

namespace LeaseApi.Implementation;

/// <summary>
/// Service for retrieving lease schedules or starting async batch processing when needed.
/// Uses shared SQLite cache for state and deduplicates batch triggers.
/// </summary>
public class GetOrProcessScheduleNoticeOfLeaseService(
    IParseScheduleFunctionClient functionClient,
    ILeaseCache cache,
    ILogger<GetOrProcessScheduleNoticeOfLeaseService> logger)
    : IGetOrProcessScheduleNoticeOfLeaseService
{
    private readonly IParseScheduleFunctionClient _functionClient = functionClient;
    private readonly ILeaseCache _cache = cache;
    private readonly ILogger<GetOrProcessScheduleNoticeOfLeaseService> _logger = logger;

    private static readonly SemaphoreSlim BatchTriggerLock = new(initialCount: 1, maxCount: 1);

    // Prevent being stuck in "processing" forever if the Function is down / never completes.
    // In production you'd likely use a real job queue + heartbeat instead.
    private static readonly TimeSpan ProcessingTimeout = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Attempts to retrieve a completed lease schedule from cache.
    /// </summary>
    public Ok<ScheduleNoticeOfLease>? TryGetCompleted(string titleNumber)
    {
        titleNumber = NormalizeTitleNumber(titleNumber);

        if (_cache.TryGetCompleted(titleNumber, out var result))
        {
            return TypedResults.Ok(result);
        }
        return null;
    }

    /// <summary>
    /// Gets lease schedule data by title number or initiates batch processing if needed.
    /// Implements deduplication to prevent multiple concurrent batch triggers.
    /// </summary>
    public Results<
        Ok<ScheduleNoticeOfLease>,
        Accepted<ProcessingStartedResponse>,
        NotFound<ScheduleNoticeOfLeaseNotFoundResponse>,
        ProblemHttpResult> GetOrInitiateProcessing(string titleNumber)
    {
        titleNumber = NormalizeTitleNumber(titleNumber);

        // 1. Already completed → return cached data
        if (_cache.TryGetCompleted(titleNumber, out var data))
        {
            return TypedResults.Ok(data);
        }

        // 2. If batch has completed at least once, then a cache miss means "not found".
        // This must take precedence over per-title "Processing" rows, which may remain from earlier requests.
        if (_cache.GetLastProcessingCompleteTime().HasValue)
        {
            // Optional cleanup: if the user previously started processing for this key, mark it as failed
            // to avoid the status endpoint reporting "processing" forever.
            if (_cache.IsProcessing(titleNumber))
            {
                _cache.SetFailed(titleNumber, "Title number not found (batch processing completed).");
            }

            return TypedResults.NotFound(CreateNotFoundResponse(titleNumber));
        }

        // 3. If currently processing but looks stuck, fail it so the user can retry
        // (TryStartProcessing already allows retry when status == Failed)
        if (TryFailIfStuckProcessing(titleNumber))
        {
            var entry = _cache.Get(titleNumber);
            return TypedResults.Problem(
                detail: entry?.ErrorMessage ?? "Processing timed out",
                statusCode: 500,
                title: "Processing timed out");
        }

        // 4. Currently processing → return processing status
        if (_cache.IsProcessing(titleNumber))
        {
            return CreateProcessingResponse(titleNumber);
        }

        // 5. First time → claim processing slot & trigger batch (deduplicated)
        if (_cache.TryStartProcessing(titleNumber))
        {
            _ = TriggerBatchOnceAsync(titleNumber); // fire-and-forget with deduplication
            return TypedResults.Accepted($"/status/{titleNumber}", CreateStartedResponse(titleNumber));
        }

        // 6. Race condition lost or failed status
        var existing = _cache.Get(titleNumber);
        if (existing?.Status == ProcessingStatus.Failed)
        {
            return TypedResults.Problem(
                detail: existing.ErrorMessage ?? "Unknown processing error",
                statusCode: 500,
                title: "Processing failed");
        }

        // Rare fallback: concurrent race or unexpected state
        return TypedResults.NotFound(CreateNotFoundResponse(titleNumber));
    }

    /// <summary>
    /// Gets the current status for a title number without initiating new processing.
    /// Same logic as GetOrInitiateProcessing but without the trigger.
    /// </summary>
    public Results<
        Ok<ScheduleNoticeOfLease>,
        Accepted<ProcessingStartedResponse>,
        NotFound<ScheduleNoticeOfLeaseNotFoundResponse>,
        ProblemHttpResult> GetStatus(string titleNumber)
    {
        titleNumber = NormalizeTitleNumber(titleNumber);

        // Same logic as GetOrInitiateProcessing WITHOUT triggering new processing
        if (_cache.TryGetCompleted(titleNumber, out var data))
        {
            return TypedResults.Ok(data);
        }

        // If batch completed, missing title is definitive 404.
        // This must take precedence over per-title Processing.
        if (_cache.GetLastProcessingCompleteTime().HasValue)
        {
            if (_cache.IsProcessing(titleNumber))
            {
                _cache.SetFailed(titleNumber, "Title number not found (batch processing completed).");
            }

            return TypedResults.NotFound(CreateNotFoundResponse(titleNumber));
        }

        // If currently processing but looks stuck, fail it so the user can retry
        if (TryFailIfStuckProcessing(titleNumber))
        {
            var entry = _cache.Get(titleNumber);
            return TypedResults.Problem(
                detail: entry?.ErrorMessage ?? "Processing timed out",
                statusCode: 500,
                title: "Processing timed out");
        }

        if (_cache.IsProcessing(titleNumber))
        {
            return CreateProcessingResponse(titleNumber);
        }

        var entry2 = _cache.Get(titleNumber);
        if (entry2?.Status == ProcessingStatus.Failed)
        {
            return TypedResults.Problem(
                detail: entry2.ErrorMessage ?? "Unknown error",
                statusCode: 500,
                title: "Processing failed");
        }

        return TypedResults.NotFound(CreateNotFoundResponse(titleNumber));
    }

    /// <summary>
    /// Triggers the Azure Function batch processing exactly once using a semaphore lock.
    /// Subsequent calls while processing return immediately (deduplication).
    /// </summary>
    private async Task TriggerBatchOnceAsync(string requestingTitleNumber)
    {
        // Try to acquire lock without blocking - if already locked, skip
        if (!await BatchTriggerLock.WaitAsync(0))
        {
            _logger.LogDebug("Batch trigger already in progress — skipping");
            return;
        }

        try
        {
            // Double-check: batch might have completed while waiting
            var lastComplete = _cache.GetLastProcessingCompleteTime();
            if (lastComplete.HasValue)
            {
                _logger.LogInformation("Batch already completed at {Time} — skipping re-trigger", lastComplete.Value);
                return;
            }

            _logger.LogInformation("Triggering full batch parse (first time)");
            await _functionClient.ParseAllSchedulesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to trigger batch processing");

            // Don't leave the title stuck in "processing" forever.
            // Mark it as failed so the user can retry and we'll re-trigger.
            _cache.SetFailed(
                requestingTitleNumber,
                $"Failed to start parsing: {ex.Message}. Ensure the Azure Function is running (default: http://localhost:7071) and retry.");
        }
        finally
        {
            BatchTriggerLock.Release();
        }
    }

    /// <summary>
    /// Detects "stuck" processing (e.g. Function not running) and marks the title as failed
    /// so a subsequent call can retry.
    /// </summary>
    private bool TryFailIfStuckProcessing(string titleNumber)
    {
        var entry = _cache.Get(titleNumber);
        if (entry is null) return false;
        if (entry.Status != ProcessingStatus.Processing) return false;

        var age = DateTime.UtcNow - entry.UpdatedAt;
        if (age <= ProcessingTimeout) return false;

        var msg =
            $"Processing timed out after {(int)ProcessingTimeout.TotalSeconds}s. " +
            "The Azure Function may not be running. Please retry.";

        _logger.LogWarning("Timing out processing for {TitleNumber}. Age={Age}", titleNumber, age);
        _cache.SetFailed(titleNumber, msg);

        return true;
    }

    private static string NormalizeTitleNumber(string titleNumber) =>
        (titleNumber ?? string.Empty).Trim();

    /// <summary>
    /// Creates a 202 Accepted response for ongoing processing.
    /// </summary>
    private static Accepted<ProcessingStartedResponse> CreateProcessingResponse(string titleNumber) =>
        TypedResults.Accepted($"/status/{titleNumber}", new ProcessingStartedResponse(
            Status: "processing",
            Message: "Lease schedule is being processed",
            TitleNumber: titleNumber,
            StatusEndpoint: $"/status/{titleNumber}",
            Note: "Poll the status endpoint for updates"
        ));

    /// <summary>
    /// Creates processing started response with Azure Function note.
    /// </summary>
    private static ProcessingStartedResponse CreateStartedResponse(string titleNumber) => new(
        Status: "processing",
        Message: "Processing started. Check status endpoint for updates.",
        TitleNumber: titleNumber,
        StatusEndpoint: $"/status/{titleNumber}",
        Note: "Ensure Azure Function is running (default: http://localhost:7071)"
    );

    /// <summary>
    /// Creates a 404 Not Found response for missing titles.
    /// </summary>
    private static ScheduleNoticeOfLeaseNotFoundResponse CreateNotFoundResponse(string titleNumber) => new(
        TitleNumber: titleNumber,
        Message: $"Title number {titleNumber} not found"
    );
}