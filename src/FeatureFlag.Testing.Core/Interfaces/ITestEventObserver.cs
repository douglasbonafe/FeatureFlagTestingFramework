using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Interfaces;

/// <summary>
/// Observer pattern (GoF) — receives test lifecycle events from the runner.
/// </summary>
public interface ITestEventObserver
{
    Task OnSuiteStartedAsync(string suiteName);
    Task OnScenarioCompletedAsync(TestResult result);
    Task OnSuiteCompletedAsync(TestSuiteResult suiteResult);
}
