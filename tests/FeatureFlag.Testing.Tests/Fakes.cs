using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Providers;

namespace FeatureFlag.Testing.Tests;

/// <summary>Provider that records calls and can be told to fail on restore.</summary>
internal sealed class RecordingProvider : IFeatureFlagProvider
{
    private readonly InMemoryFeatureFlagProvider _inner;

    public RecordingProvider(params FeatureFlagState[] initial) => _inner = new InMemoryFeatureFlagProvider(initial);

    public List<string> Calls { get; } = [];
    public string? FailRestoreOf { get; set; }
    public bool Healthy { get => _inner.Healthy; set => _inner.Healthy = value; }
    public IReadOnlyCollection<string> OverriddenKeys => _inner.OverriddenKeys;
    public string ProviderId => "recording";

    public Task OverrideFlagAsync(FeatureFlagState state, CancellationToken ct = default)
    {
        Calls.Add($"override {state}");
        return _inner.OverrideFlagAsync(state, ct);
    }

    public Task RemoveOverrideAsync(string flagKey, CancellationToken ct = default)
    {
        Calls.Add($"restore {flagKey}");
        if (string.Equals(flagKey, FailRestoreOf, StringComparison.OrdinalIgnoreCase))
            throw new IOException($"flag service rejected restore of {flagKey}");
        return _inner.RemoveOverrideAsync(flagKey, ct);
    }

    public Task RemoveAllOverridesAsync(CancellationToken ct = default) => _inner.RemoveAllOverridesAsync(ct);
    public Task<FeatureFlagState> GetFlagStateAsync(string flagKey, CancellationToken ct = default) => _inner.GetFlagStateAsync(flagKey, ct);

    public Task<IReadOnlyList<string>> ListFlagKeysAsync(CancellationToken ct = default)
    {
        Calls.Add("list");
        return _inner.ListFlagKeysAsync(ct);
    }

    public Task<bool> IsHealthyAsync(CancellationToken ct = default)
    {
        Calls.Add("health");
        return _inner.IsHealthyAsync(ct);
    }
}

/// <summary>Component whose outcome per call is scripted, to exercise decorators.</summary>
internal sealed class ScriptedComponent : ITestComponent
{
    private readonly Queue<TestStatus> _script;

    public ScriptedComponent(params TestStatus[] script) => _script = new Queue<TestStatus>(script);

    public int Calls { get; private set; }
    public string Id => "scripted";
    public string Name => "Scripted";
    public string? Description => null;
    public IReadOnlyList<FeatureFlagState> RequiredFlagStates { get; init; } = [];
    public bool ShouldExecute(TestContext context) => true;

    public Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context)
    {
        Calls++;
        var status = _script.Count > 1 ? _script.Dequeue() : _script.Peek();
        TestResult result = status switch
        {
            TestStatus.Passed => TestResult.Pass(Id, Name, TimeSpan.Zero, [], []),
            TestStatus.Skipped => TestResult.Skip(Id, Name, [], "skip"),
            TestStatus.Failed => TestResult.Fail(Id, Name, TimeSpan.Zero, [], [], $"failed on call {Calls}"),
            _ => TestResult.Error(Id, Name, TimeSpan.Zero, [], [], new InvalidOperationException($"error on call {Calls}")),
        };
        return Task.FromResult<IEnumerable<TestResult>>([result]);
    }
}

internal sealed class RecordingObserver : ITestEventObserver
{
    public List<string> Events { get; } = [];

    public Task OnSuiteStartedAsync(string suiteName) { Events.Add($"suite-started {suiteName}"); return Task.CompletedTask; }
    public Task OnScenarioCompletedAsync(TestResult result) { Events.Add($"scenario {result.ScenarioName} {result.Status}"); return Task.CompletedTask; }
    public Task OnSuiteCompletedAsync(TestSuiteResult suiteResult) { Events.Add($"suite-completed {suiteResult.PassedCount}/{suiteResult.TotalCount}"); return Task.CompletedTask; }
}

internal sealed class ThrowingReporter : ITestReporter
{
    public Task ReportSuiteResultAsync(TestSuiteResult suiteResult, CancellationToken ct = default) =>
        throw new IOException("disk full");
}

internal sealed class CapturingReporter : ITestReporter
{
    public List<TestSuiteResult> Reports { get; } = [];

    public Task ReportSuiteResultAsync(TestSuiteResult suiteResult, CancellationToken ct = default)
    {
        Reports.Add(suiteResult);
        return Task.CompletedTask;
    }
}

internal static class Flags
{
    public static FeatureFlagState On(string key, string? variant = null) => FeatureFlagState.Enabled(key, variant);
    public static FeatureFlagState Off(string key) => FeatureFlagState.Disabled(key);
}
