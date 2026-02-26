namespace Infrastructure.Models;

/// <summary>
/// Configuration options for the ParseSchedule Azure Function client.
/// </summary>
public sealed class ParseScheduleFunctionOptions
{
    public const string SectionName = "ParseScheduleFunction";

    /// <summary>
    /// Gets or sets the base URL of the Azure Function (e.g., http://localhost:7071 or https://yourapp.azurewebsites.net).
    /// </summary>
    public required string BaseUrl { get; set; }

    /// <summary>
    /// Gets or sets the HTTP timeout in seconds (default: 30).
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;
}
