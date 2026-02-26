using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Data;
using Persistence.Interfaces;

namespace Persistence.Extensions;

/// <summary>
/// Extension methods for registering Persistence services in the DI container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers lease cache services with SQLite backend (shared state between processes).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="connectionString">SQLite connection string (e.g., "Data Source=leasecache.db").</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSqliteLeaseCache(
        this IServiceCollection services,
        string connectionString)
    {
        // Register DbContext with factory pattern for better concurrency
        services.AddDbContextFactory<LeaseCacheDbContext>(options =>
        {
            options.UseSqlite(connectionString, sqliteOptions =>
            {
                // Enable Write-Ahead Logging for better concurrent access
                sqliteOptions.CommandTimeout(30);
            });
        });

        // Register the cache implementation
        services.AddSingleton<ILeaseCache, SqliteLeaseCache>();

        // Database initialization will happen on first use
        // This avoids BuildServiceProvider() during configuration which causes DI issues

        return services;
    }
}
