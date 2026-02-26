using LeaseApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeaseApi.Interfaces
{
    /// <summary>
    /// Service for retrieving processing status information for lease schedules.
    /// </summary>
    public interface IGetScheduleNoticeOfLeaseStatusService
    {
        /// <summary>
        /// Gets the current processing status for a specific title number.
        /// </summary>
        /// <param name="titleNumber">The title number to check status for.</param>
        /// <returns>
        /// - 200 OK with status information if found
        /// - 404 Not Found if title number not in cache
        /// </returns>
        Results<Ok<ProcessingStatusResponse>, NotFound<StatusNotFoundResponse>> GetStatus(string titleNumber);
    }
}
