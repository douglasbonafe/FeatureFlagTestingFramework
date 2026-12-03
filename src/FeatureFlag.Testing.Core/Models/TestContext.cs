using FeatureFlag.Testing.Core.Interfaces;

namespace FeatureFlag.Testing.Core.Models;

/// <summary>
/// Execution context passed to a scenario body: the effective flag states,
/// the provider the system under test reads flags from, scratch data and a log.
/// </summary>
public sealed class TestContext
{
    private readonly Dictionary<string, FeatureFlagState> _flagStates;
    private readonly Dictionary<string, object> _data;
    private readonly List<string> _logs = [];

    public string ScenarioId { get; }
    public CancellationToken CancellationToken { get; }

    /// <summary>Provider the framework overrides flags on. Null when the run has no provider.</summary>
    public IFeatureFlagProvider? FlagProvider { get; }

    public IReadOnlyDictionary<string, FeatureFlagState> FlagStates => _flagStates;
    public IReadOnlyDictionary<string, object> Data => _data;
    public IReadOnlyList<string> Logs => _logs;

    public TestContext(
        string scenarioId,
        IEnumerable<FeatureFlagState> flagStates,
        CancellationToken cancellationToken = default,
        IFeatureFlagProvider? flagProvider = null)
        : this(scenarioId, flagStates, cancellationToken, flagProvider, null)
    {
    }

    private TestContext(
        string scenarioId,
        IEnumerable<FeatureFlagState> flagStates,
        CancellationToken cancellationToken,
        IFeatureFlagProvider? flagProvider,
        IReadOnlyDictionary<string, object>? data)
    {
        ScenarioId = scenarioId;
        CancellationToken = cancellationToken;
        FlagProvider = flagProvider;

        // Later entries win, so callers can layer states without pre-deduplicating.
        _flagStates = new Dictionary<string, FeatureFlagState>(StringComparer.OrdinalIgnoreCase);
        foreach (var state in flagStates)
            _flagStates[state.FlagKey] = state;

        _data = data is null
            ? new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object>(data, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Creates a child context for <paramref name="scenarioId"/>: inherits this context's
    /// flags, provider and data, with <paramref name="overrides"/> taking precedence.
    /// </summary>
    public TestContext WithFlags(string scenarioId, IEnumerable<FeatureFlagState> overrides) =>
        new(scenarioId, _flagStates.Values.Concat(overrides), CancellationToken, FlagProvider, _data);

    public bool IsFlagEnabled(string flagKey) =>
        _flagStates.TryGetValue(flagKey, out var state) && state.IsEnabled;

    public string? GetVariant(string flagKey) =>
        _flagStates.TryGetValue(flagKey, out var state) ? state.Variant : null;

    public void Set<T>(string key, T value) where T : notnull => _data[key] = value;

    public T? Get<T>(string key) =>
        _data.TryGetValue(key, out var value) && value is T typed ? typed : default;

    /// <summary>Adds a line to the scenario log; it ends up in <see cref="TestResult.Logs"/>.</summary>
    public void Log(string message) => _logs.Add(message);
}
