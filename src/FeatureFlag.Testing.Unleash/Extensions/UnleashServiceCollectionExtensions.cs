using FeatureFlag.Testing.Core.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FeatureFlag.Testing.Unleash.Extensions;

public static class UnleashServiceCollectionExtensions
{
    /// <summary>
    /// Registers validated <see cref="UnleashConfiguration"/>, the named HttpClient "unleash"
    /// (base address, timeout, Authorization header) and <see cref="UnleashProviderFactory"/>.
    /// Invalid configuration throws <see cref="OptionsValidationException"/> on first use.
    /// </summary>
    public static IServiceCollection AddUnleashFeatureFlagProvider(
        this IServiceCollection services,
        Action<UnleashConfiguration> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<UnleashConfiguration>()
            .Configure(configure)
            .Validate(cfg => cfg.Validate().Count == 0, "Invalid Unleash configuration (ApiUrl, ApiToken, Project, Environment, HttpTimeout).");

        services.AddHttpClient(UnleashProviderFactory.HttpClientName, (sp, client) =>
        {
            var cfg = sp.GetRequiredService<IOptions<UnleashConfiguration>>().Value;
            client.BaseAddress = new Uri(cfg.ApiUrl.TrimEnd('/') + "/");
            client.Timeout = cfg.HttpTimeout;
            client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", cfg.ApiToken);
            client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        });

        services.AddLogging();
        services.AddFeatureFlagProvider<UnleashProviderFactory>();
        services.AddFeatureFlagTestingCore();
        return services;
    }
}
