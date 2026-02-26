using Contracts;
using LeaseApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeaseApi.Interfaces
{
    /// <summary>
    /// Service for retrieving lease schedule data or initiating asynchronous processing.
    /// </summary>
    public interface IGetOrProcessScheduleNoticeOfLeaseService
    {
        /// <summary>
        /// Attempts to mark a title as processing to prevent duplicate processing.
        /// </summary>
        /// <param name="titleNumber">The title number to start processing.</param>
        /// <returns>True if processing was initiated; false if already started.</returns>
        bool TryStartProcessing(string titleNumber);

        /// <summary>
        /// Attempts to retrieve cached lease data for the specified title number.
        /// </summary>
        /// <param name="titleNumber">The title number to retrieve.</param>
        /// <returns>200 OK with lease data if found; otherwise null.</returns>
        Results<Ok, Ok<ScheduleNoticeOfLease>>? ReturnCachedIfExists(string titleNumber);

        /// <summary>
        /// Initiates asynchronous processing of lease schedules via Azure Function.
        /// </summary>
        /// <param name="titleNumber">The title number being processed.</param>
        /// <returns>202 Accepted with processing status information.</returns>
        Results<Accepted, Accepted<ProcessingStartedResponse>> GetOrProcess(string titleNumber);

        /// <summary>
        /// Handles the case where a title is not found or processing has failed.
        /// </summary>
        /// <param name="titleNumber">The title number to check.</param>
        /// <returns>404 Not Found or 500 Problem if processing failed.</returns>
        Results<NotFound, NotFound<ScheduleNoticeOfLeaseNotFoundResponse>, ProblemHttpResult> HandleNotFoundOrFailed(string titleNumber);

        /// <summary>
        /// Checks if processing has completed and the title doesn't exist in the results.
        /// </summary>
        /// <param name="titleNumber">The title number to check.</param>
        /// <returns>404 Not Found if processing is complete and title not found; otherwise null.</returns>
        Results<NotFound, NotFound<ScheduleNoticeOfLeaseNotFoundResponse>>? HandleProcessingCompleteAndNotFound(string titleNumber);

        /// <summary>
        /// Handles the case where a title is currently being processed or has already been processed.
        /// </summary>
        /// <param name="titleNumber">The title number to check.</param>
        /// <returns>202 Accepted if still processing; 404 Not Found if completed and not found; otherwise null.</returns>
        Results<Accepted, Accepted<ProcessingStartedResponse>, NotFound<ScheduleNoticeOfLeaseNotFoundResponse>>? HandleAlreadyProcessingOrDoneAndNotFound(string titleNumber);

        /// <summary>
        /// Gets lease schedule data by title number or schedules processing if not cached.
        /// Implements non-blocking async workflow with status tracking.
        /// </summary>
        /// <param name="titleNumber">The title number to retrieve.</param>
        /// <returns>
        /// - 200 OK with lease data if cached
        /// - 202 Accepted if processing
        /// - 404 Not Found if doesn't exist
        /// - 500 Problem if processing failed
        /// </returns>
        Results<Ok<ScheduleNoticeOfLease>, Accepted<ProcessingStartedResponse>, NotFound<ScheduleNoticeOfLeaseNotFoundResponse>, ProblemHttpResult> GetItemOrScheduleProcessing(string titleNumber);
    }
}
