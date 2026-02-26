using Contracts;
using Infrastructure.Interfaces;
using LeaseApi.Interfaces;
using LeaseApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Persistence.Interfaces;
using Persistence.Models;

namespace LeaseApi.Implementation
{
    /// <summary>
    /// Service implementation for managing lease schedule retrieval and asynchronous processing workflow.
    /// Handles caching, status tracking, and Azure Function invocation.
    /// </summary>
    public class GetOrProcessScheduleNoticeOfLeaseService(IParseScheduleFunctionClient parseScheduleFunctionClient, ILeaseCache cache, ILogger<GetOrProcessScheduleNoticeOfLeaseService> logger) : IGetOrProcessScheduleNoticeOfLeaseService
    {

        private readonly IParseScheduleFunctionClient _parseScheduleFunctionClient = parseScheduleFunctionClient;
        private readonly ILeaseCache _cache = cache;
        private readonly ILogger<GetOrProcessScheduleNoticeOfLeaseService> _logger = logger;

        /// <inheritdoc />
        public Results<Ok, Ok<ScheduleNoticeOfLease>>? ReturnCachedIfExists(string titleNumber)
        {
            if (_cache.TryGetCompleted(titleNumber, out ScheduleNoticeOfLease? result))
            {
                return TypedResults.Ok(result);
            }

            return null;
        }

        /// <inheritdoc />
        public bool TryStartProcessing(string titleNumber) => _cache.TryStartProcessing(titleNumber);

        /// <inheritdoc />
        public Results<Accepted, Accepted<ProcessingStartedResponse>> GetOrProcess(string titleNumber)
        {
            // Trigger Function in background (fire-and-forget)
            // Function will write results directly to shared SQLite cache
            _ = Task.Run(async () =>
            {
                try
                {
                    await _parseScheduleFunctionClient.ParseAllSchedulesAsync();
                }
                catch (HttpRequestException ex)
                {
                    // Function service is unavailable
                    var errorMsg = $"Unable to connect to parsing service: {ex.Message}";
                    _cache.SetFailed(titleNumber, errorMsg);
                }
                catch (Exception ex)
                {
                    // Other errors
                    _cache.SetFailed(titleNumber, ex.Message);
                }
            });

            return TypedResults.Accepted($"/status/{titleNumber}", new ProcessingStartedResponse(
                Status: "processing",
                Message: "Processing started. Check status endpoint for updates.",
                TitleNumber: titleNumber,
                StatusEndpoint: $"/status/{titleNumber}",
                Note: "Make sure Azure Function is running on http://localhost:7051"
            ));
        }

        /// <inheritdoc />
        public Results<NotFound, NotFound<ScheduleNoticeOfLeaseNotFoundResponse>, ProblemHttpResult> HandleNotFoundOrFailed(string titleNumber)
        {
            // Check if failed
            var failedEntry = _cache.Get(titleNumber);
            if (failedEntry?.Status == ProcessingStatus.Failed)
            {
                return TypedResults.Problem(
                    detail: failedEntry.ErrorMessage,
                    statusCode: 500,
                    title: "Processing failed");
            }

            return TypedResults.NotFound(new ScheduleNoticeOfLeaseNotFoundResponse(
                 TitleNumber: titleNumber,
                 Message: $"Title number {titleNumber} not found"
            ));
        }

        /// <inheritdoc />
        public Results<NotFound, NotFound<ScheduleNoticeOfLeaseNotFoundResponse>>? HandleProcessingCompleteAndNotFound(string titleNumber)
        {
            var lastProcessingComplete = _cache.GetLastProcessingCompleteTime();
            if (lastProcessingComplete.HasValue)
            {
                // Processing completed before, title not in cache = doesn't exist
                _logger.LogInformation("Title {TitleNumber} not found - processing already completed at {Time}",
                    titleNumber, lastProcessingComplete.Value);

                return TypedResults.NotFound(new ScheduleNoticeOfLeaseNotFoundResponse(
                    TitleNumber: titleNumber,
                    Message: $"Title number {titleNumber} not found"
                ));
            }

            return null;
        }

        /// <inheritdoc />
        public Results<Accepted, Accepted<ProcessingStartedResponse>, NotFound<ScheduleNoticeOfLeaseNotFoundResponse>>? HandleAlreadyProcessingOrDoneAndNotFound(string titleNumber)
        {
            if (_cache.IsProcessing(titleNumber))
            {
                // Check if processing has completed since we started
                var entry = _cache.Get(titleNumber);
                var lastComplete = _cache.GetLastProcessingCompleteTime();
                // If processing completed after this entry was created, title doesn't exist
                if (lastComplete.HasValue && entry is not null && lastComplete.Value > entry.CreatedAt)
                {
                    _logger.LogInformation("Title {TitleNumber} not found after processing completed", titleNumber);
                    _cache.SetFailed(titleNumber, "Title number not found in HMLR data");

                    return TypedResults.NotFound(new ScheduleNoticeOfLeaseNotFoundResponse(
                        TitleNumber: titleNumber,
                        Message: $"Title number {titleNumber} not found"
                    ));
                }

                return TypedResults.Accepted($"/status/{titleNumber}", new ProcessingStartedResponse(
                    Status: "processing",
                    Message: "Lease schedule is being processed",
                    TitleNumber: titleNumber,
                    StatusEndpoint: $"/status/{titleNumber}",
                    Note: "Check status endpoint for updates"
                ));
            }
            return null;
        }

        /// <inheritdoc />
        public Results<Ok<ScheduleNoticeOfLease>, Accepted<ProcessingStartedResponse>, NotFound<ScheduleNoticeOfLeaseNotFoundResponse>, ProblemHttpResult> GetItemOrScheduleProcessing(string titleNumber)
        {
            // Check cache first
            if (_cache.TryGetCompleted(titleNumber, out ScheduleNoticeOfLease? result))
            {
                return TypedResults.Ok(result);
            }

            // Check if processing
            if (_cache.IsProcessing(titleNumber))
            {
                // Check if processing has completed since we started
                var entry = _cache.Get(titleNumber);
                var lastComplete = _cache.GetLastProcessingCompleteTime();

                // If processing completed after this entry was created, title doesn't exist
                if (lastComplete.HasValue && entry is not null && lastComplete.Value > entry.CreatedAt)
                {
                    _logger.LogInformation("Title {TitleNumber} not found after processing completed", titleNumber);
                    _cache.SetFailed(titleNumber, "Title number not found in HMLR data");

                    return TypedResults.NotFound(new ScheduleNoticeOfLeaseNotFoundResponse(
                        TitleNumber: titleNumber,
                        Message: $"Title number {titleNumber} not found"
                    ));
                }

                return TypedResults.Accepted($"/status/{titleNumber}", new ProcessingStartedResponse(
                    Status: "processing",
                    Message: "Lease schedule is being processed",
                    TitleNumber: titleNumber,
                    StatusEndpoint: $"/status/{titleNumber}",
                    Note: null
                ));
            }

            // Check if processing has ever completed - if so, title doesn't exist
            var lastProcessingComplete = _cache.GetLastProcessingCompleteTime();
            if (lastProcessingComplete.HasValue)
            {
                _logger.LogInformation("Title {TitleNumber} not found - processing already completed at {Time}",
                    titleNumber, lastProcessingComplete.Value);

                return TypedResults.NotFound(new ScheduleNoticeOfLeaseNotFoundResponse(
                    TitleNumber: titleNumber,
                    Message: $"Title number {titleNumber} not found"
                ));
            }

            // Not found - trigger processing (first time only)
            if (TryStartProcessing(titleNumber))
            {
                // Trigger Function in background (fire-and-forget)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _parseScheduleFunctionClient.ParseAllSchedulesAsync();
                    }
                    catch (HttpRequestException ex)
                    {
                        var errorMsg = $"Unable to connect to parsing service: {ex.Message}";
                        _cache.SetFailed(titleNumber, errorMsg);
                    }
                    catch (Exception ex)
                    {
                        _cache.SetFailed(titleNumber, ex.Message);
                    }
                });

                return TypedResults.Accepted($"/status/{titleNumber}", new ProcessingStartedResponse(
                    Status: "processing",
                    Message: "Processing started. Check status endpoint for updates.",
                    TitleNumber: titleNumber,
                    StatusEndpoint: $"/status/{titleNumber}",
                    Note: "Make sure Azure Function is running on http://localhost:7071"
                ));
            }

            // Check if failed
            var failedEntry = _cache.Get(titleNumber);
            if (failedEntry?.Status == ProcessingStatus.Failed)
            {
                return TypedResults.Problem(
                    detail: failedEntry.ErrorMessage,
                    statusCode: 500,
                    title: "Processing failed");
            }

            return TypedResults.NotFound(new ScheduleNoticeOfLeaseNotFoundResponse(
                 TitleNumber: titleNumber,
                 Message: $"Title number {titleNumber} not found"
            ));
        }
    }
}
