using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Providers;

/// <summary>
/// Thread-safe in-memory flag store. Useful as the flag source of a system under test in
/// unit/integration tests, and as a reference implementation of the override/restore contract.
/// </summary>
public sealed class InMemoryFeatureFlagProvider : IFeatureFlagProvider
{
    private readonly Dictionary<string, FeatureFlagState> _states = new(StringComparer.OrdinalIgnoreCase);

    // Original state per overridden key; null means the key did not exist before the override.
    private readonly Dictionary<string, FeatureFlagState?> _originals = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public InMemoryFeatureFlagProvider(IEnumerable<FeatureFlagState> initialStates)
    {
        foreach (var state in initialStates)
            _states[state.FlagKey] = state;
    }

    public string ProviderId => "in-memory";

    /// <summary>Lets tests simulate an outage of the flag service.</summary>
    public bool Healthy { get; set; } = true;

    public IReadOnlyCollection<string> OverriddenKeys
    {
        get { lock (_gate) return [.. _originals.Keys]; }
    }

    public Task OverrideFlagAsync(FeatureFlagState state, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(state);
        lock (_gate)
        {
            if (!_originals.ContainsKey(state.FlagKey))
                _originals[state.FlagKey] = _states.TryGetValue(state.FlagKey, out var original) ? original : null;

            _states[state.FlagKey] = state;
        }
        return Task.CompletedTask;
    }

    public Task RemoveOverrideAsync(string flagKey, CancellationToken ct = default)
    {
        lock (_gate)
        {
            if (_originals.Remove(flagKey, out var original))
            {
                if (original is null)
                    _states.Remove(flagKey);
                else
                    _states[flagKey] = original;
            }
        }
        return Task.CompletedTask;
    }

    public async Task RemoveAllOverridesAsync(CancellationToken ct = default)
    {
        foreach (var key in OverriddenKeys)
            await RemoveOverrideAsync(key, ct);
    }

    public Task<FeatureFlagState> GetFlagStateAsync(string flagKey, CancellationToken ct = default)
    {
        lock (_gate)
        {
            return Task.FromResult(_states.TryGetValue(flagKey, out var state)
                ? state
                : FeatureFlagState.Disabled(flagKey));
        }
    }

    public Task<IReadOnlyList<string>> ListFlagKeysAsync(CancellationToken ct = default)
    {
        lock (_gate) return Task.FromResult<IReadOnlyList<string>>([.. _states.Keys]);
    }

    public Task<bool> IsHealthyAsync(CancellationToken ct = default) => Task.FromResult(Healthy);
}
