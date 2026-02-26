using Contracts;

namespace Infrastructure.Interfaces;

/// <summary>
/// Client interface for invoking the ParseSchedule Azure Function.
/// </summary>
public interface IParseScheduleFunctionClient
{
    /// <summary>
    /// Invokes the Azure Function to parse all schedules concurrently.
    /// Function writes results directly to shared cache.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Task that completes when function finishes processing.</returns>
    Task ParseAllSchedulesAsync(CancellationToken cancellationToken = default);
}
