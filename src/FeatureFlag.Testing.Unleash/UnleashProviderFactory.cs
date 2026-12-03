using FeatureFlag.Testing.Core.Factories;
using FeatureFlag.Testing.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FeatureFlag.Testing.Unleash;

/// <summary>
/// Creates <see cref="UnleashFeatureFlagProvider"/> instances using the named HttpClient "unleash",
/// so base address, timeout and the Authorization header come from one place.
/// </summary>
public sealed class UnleashProviderFactory : IFeatureFlagProviderFactory
{
    public const string HttpClientName = "unleash";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly UnleashConfiguration _config;
    private readonly ILoggerFactory _loggerFactory;

    public UnleashProviderFactory(
        IHttpClientFactory httpClientFactory,
        IOptions<UnleashConfiguration> options,
        ILoggerFactory loggerFactory)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _config = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
    }

    public string ProviderId => "unleash";

    public IFeatureFlagProvider Create() =>
        new UnleashFeatureFlagProvider(
            _httpClientFactory.CreateClient(HttpClientName),
            _config,
            _loggerFactory.CreateLogger<UnleashFeatureFlagProvider>());
}
