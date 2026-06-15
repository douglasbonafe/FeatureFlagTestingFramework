using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Interfaces;

/// <summary>
/// Abstraction over any feature flag backend (Unleash, LaunchDarkly, etc.).
/// Follows ISP — consumers only depend on what they use.
/// </summary>
public interface IFeatureFlagProvider
{
    /// <summary>Provider identifier (e.g., "unleash", "launchdarkly").</summary>
    string ProviderId { get; }

    /// <summary>Override the state of a flag for test isolation purposes.</summary>
    Task OverrideFlagAsync(FeatureFlagState state, CancellationToken ct = default);

    /// <summary>Remove a test override, restoring the original flag state.</summary>
    Task RemoveOverrideAsync(string flagKey, CancellationToken ct = default);

    /// <summary>Remove all overrides set during the current test session.</summary>
    Task RemoveAllOverridesAsync(CancellationToken ct = default);

    /// <summary>Read the current evaluated state of a flag.</summary>
    Task<FeatureFlagState> GetFlagStateAsync(string flagKey, string? userId = null, CancellationToken ct = default);

    /// <summary>List all known flag keys available in the provider.</summary>
    Task<IReadOnlyList<string>> ListFlagKeysAsync(CancellationToken ct = default);

    /// <summary>Verify the provider connection is healthy.</summary>
    Task<bool> IsHealthyAsync(CancellationToken ct = default);
}
