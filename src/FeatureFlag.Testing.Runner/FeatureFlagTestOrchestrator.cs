using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Observers;

namespace FeatureFlag.Testing.Runner;

/// <summary>
/// High-level façade that coordinates flag overrides, suite execution, and cleanup.
/// Implements the Façade GoF pattern: consumers call one method instead of orchestrating
/// provider + runner + reporter interactions themselves.
/// </summary>
public sealed class FeatureFlagTestOrchestrator
{
    private readonly ITestRunner _runner;
    private readonly IFeatureFlagProvider _provider;
    private readonly TestEventBus _eventBus;
    private readonly IReadOnlyList<ITestReporter> _reporters;

    public FeatureFlagTestOrchestrator(
        ITestRunner runner,
        IFeatureFlagProvider provider,
        TestEventBus eventBus,
        IEnumerable<ITestReporter> reporters)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _reporters = (reporters ?? []).ToList().AsReadOnly();
    }

    /// <summary>
    /// Overrides all specified flags, runs the component, then restores overrides in a finally block.
    /// This guarantees cleanup even if the suite throws.
    /// </summary>
    public async Task<TestSuiteResult> RunWithFlagStatesAsync(
        ITestComponent component,
        IEnumerable<FeatureFlagState> flagStates,
        CancellationToken ct = default)
    {
        var stateList = flagStates.ToList();

        // Override flags before the run.
        foreach (var state in stateList)
        {
            ct.ThrowIfCancellationRequested();
            await _provider.OverrideFlagAsync(state, ct);
        }

        try
        {
            return await _runner.RunAsync(component, ct);
        }
        finally
        {
            // Always clean up, even on failure or cancellation.
            foreach (var state in stateList)
            {
                try { await _provider.RemoveOverrideAsync(state.FlagKey, CancellationToken.None); }
                catch { /* best-effort cleanup */ }
            }
        }
    }

    /// <summary>
    /// Runs the component once per flag-state combination (matrix), collecting all results
    /// into a single aggregated <see cref="TestSuiteResult"/>.
    /// Useful for smoke-testing all permutations of flag combinations in one pass.
    /// </summary>
    public async Task<TestSuiteResult> RunMatrixAsync(
        ITestComponent component,
        IEnumerable<IEnumerable<FeatureFlagState>> flagStateCombinations,
        CancellationToken ct = default)
    {
        var allResults = new List<TestResult>();
        var startedAt = DateTimeOffset.UtcNow;
        var combinationIndex = 0;

        foreach (var combination in flagStateCombinations)
        {
            ct.ThrowIfCancellationRequested();

            combinationIndex++;
            var comboList = combination.ToList();

            var suiteResult = await RunWithFlagStatesAsync(component, comboList, ct);
            allResults.AddRange(suiteResult.Results);
        }

        var completedAt = DateTimeOffset.UtcNow;
        var aggregated = new TestSuiteResult(
            $"{component.Name} — Matrix ({combinationIndex} combination(s))",
            allResults,
            startedAt,
            completedAt);

        // Notify reporters of the aggregated result.
        foreach (var reporter in _reporters)
        {
            try { await reporter.ReportSuiteResultAsync(aggregated, ct); }
            catch { /* best-effort */ }
        }

        return aggregated;
    }
}
