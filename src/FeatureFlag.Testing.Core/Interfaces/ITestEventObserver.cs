using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Interfaces;

/// <summary>
/// Observer pattern (GoF) — receives test lifecycle events.
/// </summary>
public interface ITestEventObserver
{
    Task OnScenarioStartedAsync(string scenarioId, string scenarioName, IReadOnlyList<FeatureFlagState> flagStates);
    Task OnScenarioCompletedAsync(TestResult result);
    Task OnSuiteStartedAsync(string suiteName);
    Task OnSuiteCompletedAsync(TestSuiteResult suiteResult);
}
