using Contracts;
using Persistence.Models;

namespace Persistence.Interfaces;

/// <summary>
/// Defines operations for caching and retrieving lease data with processing state management.
/// </summary>
public interface ILeaseCache
{
    /// <summary>
    /// Attempts to retrieve a cache entry for the specified title number.
    /// </summary>
    /// <param name="titleNumber">The title number to look up.</param>
    /// <returns>The cache entry if found; otherwise, null.</returns>
    CacheEntry? Get(string titleNumber);

    /// <summary>
    /// Attempts to mark a title as processing if it hasn't been started yet.
    /// This is an atomic operation to prevent duplicate processing.
    /// </summary>
    /// <param name="titleNumber">The title number to start processing.</param>
    /// <returns>True if processing was initiated; false if already processing or completed.</returns>
    bool TryStartProcessing(string titleNumber);

    /// <summary>
    /// Stores the completed parsing result for a title number.
    /// </summary>
    /// <param name="titleNumber">The title number.</param>
    /// <param name="data">The parsed lease result entry.</param>
    void SetCompleted(string titleNumber, ScheduleNoticeOfLease data);

    /// <summary>
    /// Marks a title's processing as failed with an error message.
    /// </summary>
    /// <param name="titleNumber">The title number.</param>
    /// <param name="errorMessage">Description of the error that occurred.</param>
    void SetFailed(string titleNumber, string errorMessage);

    /// <summary>
    /// Gets all completed lease entries (for bulk retrieval scenarios).
    /// </summary>
    /// <returns>Collection of all successfully parsed lease entries.</returns>
    IEnumerable<ScheduleNoticeOfLease> GetAllCompleted();

    /// <summary>
    /// Checks if a title number is currently being processed.
    /// </summary>
    /// <param name="titleNumber">The title number to check.</param>
    /// <returns>True if currently processing; otherwise, false.</returns>
    bool IsProcessing(string titleNumber);

    /// <summary>
    /// Checks if a title number has been completed successfully.
    /// </summary>
    /// <param name="titleNumber">The title number to check.</param>
    /// <returns>True if completed successfully; otherwise, false.</returns>
    bool IsCompleted(string titleNumber);

    /// <summary>
    /// Attempts to get completed lease data for a title number.
    /// </summary>
    /// <param name="titleNumber">The title number to retrieve.</param>
    /// <param name="data">The lease data if found and completed.</param>
    /// <returns>True if data was found and completed; otherwise, false.</returns>
    bool TryGetCompleted(string titleNumber, out ScheduleNoticeOfLease? data);

    /// <summary>
    /// Stores multiple completed parsing results in bulk.
    /// Useful for caching all results from batch processing.
    /// </summary>
    /// <param name="results">Collection of parsed lease entries to cache.</param>
    void SetBulkCompleted(IEnumerable<ScheduleNoticeOfLease> results);

    /// <summary>
    /// Marks that a complete processing cycle has finished.
    /// Used to determine if a title truly doesn't exist vs still processing.
    /// </summary>
    void MarkProcessingComplete();

    /// <summary>
    /// Gets the timestamp of the last complete processing cycle.
    /// </summary>
    DateTime? GetLastProcessingCompleteTime();
}
