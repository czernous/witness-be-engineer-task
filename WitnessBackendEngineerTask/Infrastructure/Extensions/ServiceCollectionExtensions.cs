using Infrastructure.Clients;
using Infrastructure.Interfaces;
using Infrastructure.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Extensions;

/// <summary>
/// Extension methods for registering Infrastructure services in the DI container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers HMLR API client services with the specified configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddHmlrApiClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind configuration
        services.Configure<HmlrApiOptions>(
            configuration.GetSection(HmlrApiOptions.SectionName));

        // Register HTTP client
        services.AddHttpClient<IHmlrApiClient, HmlrApiClient>();

        return services;
    }

    /// <summary>
    /// Registers HMLR API client services with manual configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configureOptions">Action to configure the options.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddHmlrApiClient(
        this IServiceCollection services,
        Action<HmlrApiOptions> configureOptions)
    {
        services.Configure(configureOptions);
        services.AddHttpClient<IHmlrApiClient, HmlrApiClient>();

        return services;
    }

    /// <summary>
    /// Registers ParseSchedule Azure Function client services with the specified configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddParseScheduleFunctionClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind configuration
        services.Configure<ParseScheduleFunctionOptions>(
            configuration.GetSection(ParseScheduleFunctionOptions.SectionName));

        // Register HTTP client
        services.AddHttpClient<IParseScheduleFunctionClient, ParseScheduleFunctionClient>();

        return services;
    }

    /// <summary>
    /// Registers ParseSchedule Azure Function client services with manual configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configureOptions">Action to configure the options.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddParseScheduleFunctionClient(
        this IServiceCollection services,
        Action<ParseScheduleFunctionOptions> configureOptions)
    {
        services.Configure(configureOptions);
        services.AddHttpClient<IParseScheduleFunctionClient, ParseScheduleFunctionClient>();

        return services;
    }
}
