using FeatureFlag.Testing.Core.Interfaces;

namespace FeatureFlag.Testing.Core.Factories;

/// <summary>
/// Registry of provider factories keyed by provider id (case-insensitive).
/// When resolved from DI it is pre-populated with every registered <see cref="IFeatureFlagProviderFactory"/>.
/// </summary>
public sealed class FeatureFlagProviderRegistry
{
    private readonly Dictionary<string, IFeatureFlagProviderFactory> _factories =
        new(StringComparer.OrdinalIgnoreCase);

    public FeatureFlagProviderRegistry() { }

    public FeatureFlagProviderRegistry(IEnumerable<IFeatureFlagProviderFactory> factories)
    {
        foreach (var factory in factories)
            Register(factory);
    }

    public void Register(IFeatureFlagProviderFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factories[factory.ProviderId] = factory;
    }

    public IFeatureFlagProvider Create(string providerId)
    {
        if (!_factories.TryGetValue(providerId, out var factory))
            throw new InvalidOperationException(
                $"No factory registered for provider '{providerId}'. Registered: {string.Join(", ", RegisteredProviderIds)}");

        return factory.Create();
    }

    public IReadOnlyList<string> RegisteredProviderIds =>
        [.. _factories.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase)];
}
