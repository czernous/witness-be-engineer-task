namespace Infrastructure.Models;

/// <summary>
/// Configuration options for the HMLR API client.
/// </summary>
public sealed class HmlrApiOptions
{
    /// <summary>
    /// Configuration section name in appsettings.json.
    /// </summary>
    public const string SectionName = "HmlrApi";

    /// <summary>
    /// Gets or sets the base URL of the HMLR API.
    /// </summary>
    /// <example>https://localhost:7203</example>
    public string BaseUrl { get; set; } = "https://localhost:7203";

    /// <summary>
    /// Gets or sets the Basic Authentication username.
    /// </summary>
    public string Username { get; set; } = "username";

    /// <summary>
    /// Gets or sets the Basic Authentication password.
    /// </summary>
    public string Password { get; set; } = "password";

    /// <summary>
    /// Gets or sets the HTTP request timeout in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;
}
