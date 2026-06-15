namespace FeatureFlag.Testing.Core.Models;

/// <summary>
/// Execution context passed to every test scenario.
/// Carries flag states, metadata and cancellation support.
/// </summary>
public sealed class TestContext
{
    private readonly Dictionary<string, FeatureFlagState> _flagStates;
    private readonly Dictionary<string, object> _data;

    public string ScenarioId { get; }
    public DateTimeOffset StartedAt { get; }
    public CancellationToken CancellationToken { get; }
    public IReadOnlyDictionary<string, FeatureFlagState> FlagStates => _flagStates;
    public IReadOnlyDictionary<string, object> Data => _data;

    public TestContext(
        string scenarioId,
        IEnumerable<FeatureFlagState> flagStates,
        CancellationToken cancellationToken = default)
    {
        ScenarioId = scenarioId;
        StartedAt = DateTimeOffset.UtcNow;
        CancellationToken = cancellationToken;
        _flagStates = flagStates.ToDictionary(f => f.FlagKey, StringComparer.OrdinalIgnoreCase);
        _data = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    }

    public bool IsFlagEnabled(string flagKey) =>
        _flagStates.TryGetValue(flagKey, out var state) && state.IsEnabled;

    public string? GetVariant(string flagKey) =>
        _flagStates.TryGetValue(flagKey, out var state) ? state.Variant : null;

    public void Set<T>(string key, T value) where T : notnull =>
        _data[key] = value;

    public T? Get<T>(string key) =>
        _data.TryGetValue(key, out var value) && value is T typed ? typed : default;
}
