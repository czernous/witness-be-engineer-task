using LeaseApi.Interfaces;
using LeaseApi.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Persistence.Interfaces;

namespace LeaseApi.Implementation
{
    /// <summary>
    /// Service implementation for retrieving lease schedule processing status.
    /// </summary>
    public class GetScheduleNoticeOfLeaseStatusService(ILeaseCache cache) : IGetScheduleNoticeOfLeaseStatusService
    {
        private readonly ILeaseCache _cache = cache;

        /// <inheritdoc />
        public Results<Ok<ProcessingStatusResponse>, NotFound<StatusNotFoundResponse>> GetStatus(string titleNumber)
        {
            var entry = _cache.Get(titleNumber);

            if (entry is null)
            {
                return TypedResults.NotFound(new StatusNotFoundResponse(
                    TitleNumber: titleNumber,
                    Message: "Title number not found in cache"
                ));
            }

            return TypedResults.Ok(new ProcessingStatusResponse(
                TitleNumber: titleNumber,
                Status: entry.Status.ToString().ToLower(),
                CreatedAt: entry.CreatedAt,
                UpdatedAt: entry.UpdatedAt,
                ErrorMessage: entry.ErrorMessage
            ));
        }
    }
}
