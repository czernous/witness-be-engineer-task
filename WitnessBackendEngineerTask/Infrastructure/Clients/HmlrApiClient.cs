using Contracts;
using Infrastructure.Interfaces;
using Infrastructure.Models;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace Infrastructure.Clients;

/// <summary>
/// HTTP client implementation for calling the HMLR API with Basic Authentication.
/// </summary>
public sealed class HmlrApiClient : IHmlrApiClient
{
    private readonly HttpClient _httpClient;
    private readonly HmlrApiOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="HmlrApiClient"/> class.
    /// </summary>
    /// <param name="httpClient">The HTTP client instance (injected via IHttpClientFactory).</param>
    /// <param name="options">Configuration options for the HMLR API.</param>
    public HmlrApiClient(HttpClient httpClient, IOptions<HmlrApiOptions> options)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));

        ConfigureHttpClient();
    }

    /// <inheritdoc />
    public async Task<IEnumerable<RawScheduleNoticeOfLease>> GetRawSchedulesAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync("/schedules", cancellationToken);
        response.EnsureSuccessStatusCode();

        var schedules = await response.Content.ReadFromJsonAsync<List<RawScheduleNoticeOfLease>>(cancellationToken);
        return schedules ?? [];
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ScheduleNoticeOfLease>> GetParsedResultsAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync("/results", cancellationToken);
        response.EnsureSuccessStatusCode();

        var results = await response.Content.ReadFromJsonAsync<List<ScheduleNoticeOfLease>>(cancellationToken);
        return results ?? [];
    }

    /// <summary>
    /// Configures the HTTP client with base URL, authentication, and timeout.
    /// </summary>
    private void ConfigureHttpClient()
    {
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);

        // Configure Basic Authentication
        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{_options.Username}:{_options.Password}"));
        _httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Basic", credentials);
    }
}
