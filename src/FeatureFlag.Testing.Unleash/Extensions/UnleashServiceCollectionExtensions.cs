using FeatureFlag.Testing.Core.Factories;
using Microsoft.Extensions.DependencyInjection;

namespace FeatureFlag.Testing.Unleash.Extensions;

/// <summary>
/// Extension methods for registering Unleash provider services with the DI container.
/// Follows OCP: callers configure behaviour via Action delegate without modifying this class.
/// </summary>
public static class UnleashServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Unleash feature flag provider, its HttpClient (named "unleash"),
    /// configuration via the Options pattern, and the <see cref="UnleashProviderFactory"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Delegate to configure <see cref="UnleashConfiguration"/>.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddUnleashFeatureFlagProvider(
        this IServiceCollection services,
        Action<UnleashConfiguration> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        // Bind configuration via Options pattern.
        services.AddOptions<UnleashConfiguration>()
                .Configure(configure)
                .ValidateOnStart();

        // Register a named HttpClient with base address and auth header pre-applied.
        services.AddHttpClient("unleash", (sp, client) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<UnleashConfiguration>>();
            var cfg = options.Value;

            var baseUrl = cfg.ApiUrl.TrimEnd('/') + "/";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = cfg.HttpTimeout;
            client.DefaultRequestHeaders.Add("Authorization", cfg.ApiToken);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });

        // Register the factory so FeatureFlagProviderRegistry can discover it.
        services.AddSingleton<IFeatureFlagProviderFactory, UnleashProviderFactory>();

        return services;
    }
}
