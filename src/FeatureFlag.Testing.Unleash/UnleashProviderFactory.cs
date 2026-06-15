using FeatureFlag.Testing.Core.Factories;
using FeatureFlag.Testing.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FeatureFlag.Testing.Unleash;

/// <summary>
/// Abstract Factory (GoF) implementation for creating UnleashFeatureFlagProvider instances.
/// Registered as IFeatureFlagProviderFactory so the FeatureFlagProviderRegistry can
/// resolve providers by name without coupling callers to Unleash specifics.
/// </summary>
public sealed class UnleashProviderFactory : IFeatureFlagProviderFactory
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly UnleashConfiguration _config;
    private readonly ILogger<UnleashFeatureFlagProvider> _providerLogger;

    public string ProviderId => "unleash";

    public UnleashProviderFactory(
        IHttpClientFactory httpClientFactory,
        IOptions<UnleashConfiguration> options,
        ILogger<UnleashFeatureFlagProvider> providerLogger)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _config = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _providerLogger = providerLogger ?? throw new ArgumentNullException(nameof(providerLogger));
    }

    /// <summary>
    /// Creates a fully-configured <see cref="UnleashFeatureFlagProvider"/>.
    /// The named HttpClient "unleash" is resolved from the factory so base address
    /// and auth headers are applied consistently.
    /// </summary>
    public IFeatureFlagProvider Create()
    {
        var httpClient = _httpClientFactory.CreateClient("unleash");
        return new UnleashFeatureFlagProvider(httpClient, _config, _providerLogger);
    }
}
