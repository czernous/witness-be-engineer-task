using Contracts;
using LeaseApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeaseApi.Interfaces;

/// <summary>
/// Service for retrieving lease schedules or starting async batch processing when needed.
/// Implements deduplication to prevent multiple concurrent batch triggers.
/// </summary>
public interface IGetOrProcessScheduleNoticeOfLeaseService
{
    /// <summary>
    /// Attempts to retrieve a completed lease schedule from cache.
    /// </summary>
    /// <param name="titleNumber">The title number to retrieve.</param>
    /// <returns>200 OK with lease data if found; otherwise null.</returns>
    Ok<ScheduleNoticeOfLease>? TryGetCompleted(string titleNumber);

    /// <summary>
    /// Gets lease schedule data by title number or initiates batch processing if needed.
    /// Uses deduplication to prevent multiple concurrent batch triggers.
    /// </summary>
    /// <param name="titleNumber">The title number to retrieve.</param>
    /// <returns>
    /// - 200 OK with lease data if cached
    /// - 202 Accepted if processing (new or ongoing)
    /// - 404 Not Found if batch completed and title doesn't exist
    /// - 500 Problem if processing failed
    /// </returns>
    Results<
        Ok<ScheduleNoticeOfLease>,
        Accepted<ProcessingStartedResponse>,
        NotFound<ScheduleNoticeOfLeaseNotFoundResponse>,
        ProblemHttpResult> GetOrInitiateProcessing(string titleNumber);

    /// <summary>
    /// Gets the current status for a title number without initiating new processing.
    /// Useful for status polling endpoints.
    /// </summary>
    /// <param name="titleNumber">The title number to check.</param>
    /// <returns>
    /// - 200 OK with lease data if cached
    /// - 202 Accepted if processing
    /// - 404 Not Found if doesn't exist
    /// - 500 Problem if processing failed
    /// </returns>
    Results<
        Ok<ScheduleNoticeOfLease>,
        Accepted<ProcessingStartedResponse>,
        NotFound<ScheduleNoticeOfLeaseNotFoundResponse>,
        ProblemHttpResult> GetStatus(string titleNumber);
}