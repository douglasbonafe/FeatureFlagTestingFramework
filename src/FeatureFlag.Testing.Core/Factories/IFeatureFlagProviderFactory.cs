using FeatureFlag.Testing.Core.Interfaces;

namespace FeatureFlag.Testing.Core.Factories;

/// <summary>
/// Abstract Factory (GoF) — creates feature flag provider instances
/// without coupling callers to concrete implementations.
/// </summary>
public interface IFeatureFlagProviderFactory
{
    string ProviderId { get; }
    IFeatureFlagProvider Create();
}
