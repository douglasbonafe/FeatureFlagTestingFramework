using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Interfaces;

/// <summary>
/// Abstraction over a feature flag backend (Unleash, in-memory, ...).
/// The system under test reads flags through this interface; the framework
/// overrides them around each scenario and restores them afterwards.
/// </summary>
public interface IFeatureFlagProvider
{
    /// <summary>Provider identifier (e.g. "unleash", "in-memory").</summary>
    string ProviderId { get; }

    /// <summary>
    /// Force a flag into <paramref name="state"/>. The first override of a key
    /// must remember the original state so <see cref="RemoveOverrideAsync"/> can restore it.
    /// </summary>
    Task OverrideFlagAsync(FeatureFlagState state, CancellationToken ct = default);

    /// <summary>Restore the state the flag had before it was first overridden. No-op if not overridden.</summary>
    Task RemoveOverrideAsync(string flagKey, CancellationToken ct = default);

    /// <summary>Restore every flag overridden through this provider instance.</summary>
    Task RemoveAllOverridesAsync(CancellationToken ct = default);

    /// <summary>Read the current state of a flag. Unknown flags are reported as disabled.</summary>
    Task<FeatureFlagState> GetFlagStateAsync(string flagKey, CancellationToken ct = default);

    /// <summary>List all flag keys the provider knows about.</summary>
    Task<IReadOnlyList<string>> ListFlagKeysAsync(CancellationToken ct = default);

    /// <summary>Verify the provider backend is reachable.</summary>
    Task<bool> IsHealthyAsync(CancellationToken ct = default);
}
