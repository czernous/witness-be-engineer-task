using Contracts;

namespace Infrastructure.Interfaces;

/// <summary>
/// Client interface for interacting with the HMLR API.
/// </summary>
public interface IHmlrApiClient
{
    /// <summary>
    /// Retrieves all raw schedule notice of lease entries from the HMLR API.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Collection of raw schedule entries.</returns>
    Task<IEnumerable<RawScheduleNoticeOfLease>> GetRawSchedulesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the expected parsed results from the HMLR API (for comparison/testing).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Collection of parsed lease entries.</returns>
    Task<IEnumerable<ScheduleNoticeOfLease>> GetParsedResultsAsync(CancellationToken cancellationToken = default);
}
