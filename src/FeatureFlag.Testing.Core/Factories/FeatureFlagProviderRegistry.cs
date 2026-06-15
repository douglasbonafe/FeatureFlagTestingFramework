using FeatureFlag.Testing.Core.Interfaces;

namespace FeatureFlag.Testing.Core.Factories;

/// <summary>
/// Registry of provider factories — chosen factory is resolved by provider ID.
/// Combines Registry and Factory patterns.
/// </summary>
public sealed class FeatureFlagProviderRegistry
{
    private readonly Dictionary<string, IFeatureFlagProviderFactory> _factories =
        new(StringComparer.OrdinalIgnoreCase);

    public void Register(IFeatureFlagProviderFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factories[factory.ProviderId] = factory;
    }

    public IFeatureFlagProvider Create(string providerId)
    {
        if (!_factories.TryGetValue(providerId, out var factory))
            throw new InvalidOperationException($"No factory registered for provider '{providerId}'.");

        return factory.Create();
    }

    public IReadOnlyList<string> RegisteredProviderIds =>
        [.._factories.Keys];
}
