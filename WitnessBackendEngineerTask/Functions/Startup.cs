using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Infrastructure.Extensions;
using Persistence.Extensions;
using System;
using System.IO;

[assembly: FunctionsStartup(typeof(Functrions.Startup))]

namespace Functrions;

/// <summary>
/// Configures dependency injection for the Azure Function.
/// </summary>
public class Startup : FunctionsStartup
{
    public override void Configure(IFunctionsHostBuilder builder)
    {
        // Register HMLR API client (for fetching raw data)
        builder.Services.AddHmlrApiClient(options =>
        {
            options.BaseUrl = Environment.GetEnvironmentVariable("HmlrApi__BaseUrl") ?? "https://localhost:7203";
            options.Username = Environment.GetEnvironmentVariable("HmlrApi__Username") ?? "username";
            options.Password = Environment.GetEnvironmentVariable("HmlrApi__Password") ?? "password";
            options.TimeoutSeconds = 30;
        });

        // Register SQLite cache (shared with API via file)
        // Use solution root directory for database file (4 levels up from bin/Debug/net8.0)
        var currentDir = Directory.GetCurrentDirectory();
        var solutionRoot = Path.GetFullPath(Path.Combine(currentDir, "..", "..", "..", ".."));
        var dbPath = Path.Combine(solutionRoot, "leasecache.db");

        Console.WriteLine($"[Function] Current directory: {currentDir}");
        Console.WriteLine($"[Function] Using database at: {dbPath}");

        builder.Services.AddSqliteLeaseCache($"Data Source={dbPath}");
    }
}


