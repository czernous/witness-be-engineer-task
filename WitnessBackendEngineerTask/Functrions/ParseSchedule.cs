using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ScheduleNoticeOfLeaseParser;
using System.Linq;
using Infrastructure.Interfaces;
using System;
using Persistence.Interfaces;

namespace Functrions;

/// <summary>
/// Azure Function for parsing all schedule notice of lease data concurrently.
/// Writes results to shared SQLite cache as they complete.
/// </summary>
/// <remarks>
/// The function writes directly to the shared cache so API can read results immediately.
/// This enables true non-blocking async workflow with status tracking.
/// </remarks>
public class ParseScheduleFunction
{
    private readonly IHmlrApiClient _hmlrApiClient;
    private readonly ILeaseCache _cache;
    private readonly ILogger<ParseScheduleFunction> _logger;

    public ParseScheduleFunction(
        IHmlrApiClient hmlrApiClient,
        ILeaseCache cache,
        ILogger<ParseScheduleFunction> logger)
    {
        _hmlrApiClient = hmlrApiClient ?? throw new ArgumentNullException(nameof(hmlrApiClient));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// HTTP triggered function to parse all lease schedules concurrently.
    /// Writes each result to the cache as it completes.
    /// </summary>
    /// <param name="req">The HTTP request.</param>
    /// <returns>Summary of processing results.</returns>
    [FunctionName("ParseAllSchedules")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "parse")] HttpRequest req)
    {
        _logger.LogInformation("ParseAllSchedules function triggered");

        try
        {
            // Fetch all raw schedules from HMLR API
            _logger.LogInformation("Fetching raw schedules from HMLR API");
            var rawSchedules = await _hmlrApiClient.GetRawSchedulesAsync();
            var rawSchedulesList = rawSchedules.ToList();

            _logger.LogInformation("Parsing {Count} schedules concurrently", rawSchedulesList.Count);

            // Parse all schedules concurrently and write to cache as each completes
            var parseTasks = rawSchedulesList.Select(rawEntry => 
                Task.Run(async () => 
                {
                    try
                    {
                        // Parse (CPU-bound work)
                        var parsed = ScheduleParser.Parse(rawEntry);

                        // Write to cache immediately (I/O-bound)
                        // SQLite will handle write serialization with retries
                        await Task.Run(() => _cache.SetCompleted(parsed.LesseesTitle, parsed));

                        _logger.LogInformation("Parsed and cached: {TitleNumber}", parsed.LesseesTitle);

                        return (Success: true, TitleNumber: parsed.LesseesTitle);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error parsing individual schedule");
                        return (Success: false, TitleNumber: (string?)null);
                    }
                })
            );

            var results = await Task.WhenAll(parseTasks);

            var successCount = results.Count(r => r.Success);
            var failureCount = results.Count(r => !r.Success);

            _logger.LogInformation(
                "Completed: {SuccessCount} succeeded, {FailureCount} failed", 
                successCount, 
                failureCount);

            // Mark that we've completed a full processing cycle
            _cache.MarkProcessingComplete();

            return new OkObjectResult(new
            {
                totalProcessed = rawSchedulesList.Count,
                successCount,
                failureCount,
                message = "Processing complete. Results written to cache."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ParseAllSchedules function");

            return new ObjectResult(new 
            { 
                error = ex.Message
            })
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }
    }
}



