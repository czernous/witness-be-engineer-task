using Contracts;
using Infrastructure.Interfaces;
using Infrastructure.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Clients;

/// <summary>
/// HTTP client implementation for invoking the ParseSchedule Azure Function.
/// </summary>
public sealed class ParseScheduleFunctionClient : IParseScheduleFunctionClient
{
    private readonly HttpClient _httpClient;
    private readonly ParseScheduleFunctionOptions _options;
    private readonly ILogger<ParseScheduleFunctionClient> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ParseScheduleFunctionClient"/> class.
    /// </summary>
    /// <param name="httpClient">The HTTP client instance (injected via IHttpClientFactory).</param>
    /// <param name="options">Configuration options for the Azure Function.</param>
    /// <param name="logger">Logger instance.</param>
    public ParseScheduleFunctionClient(
        HttpClient httpClient, 
        IOptions<ParseScheduleFunctionOptions> options,
        ILogger<ParseScheduleFunctionClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        ConfigureHttpClient();
    }

    /// <inheritdoc />
    public async Task ParseAllSchedulesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Invoking ParseAllSchedules function");

            var response = await _httpClient.PostAsync("/api/parse", null, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "ParseAllSchedules function returned error {StatusCode}: {Error}", 
                    response.StatusCode, 
                    errorContent);

                throw new HttpRequestException($"Function returned {response.StatusCode}: {errorContent}");
            }

            _logger.LogInformation("Successfully invoked ParseAllSchedules function");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error invoking ParseAllSchedules function");
            throw;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout invoking ParseAllSchedules function");
            throw;
        }
    }

    /// <summary>
    /// Configures the HTTP client with base URL and timeout.
    /// </summary>
    private void ConfigureHttpClient()
    {
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
    }
}
