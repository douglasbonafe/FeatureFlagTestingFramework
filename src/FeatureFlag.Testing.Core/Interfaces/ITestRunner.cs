using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Interfaces;

/// <summary>
/// Orchestrates the execution of test components.
/// </summary>
public interface ITestRunner
{
    Task<TestSuiteResult> RunAsync(ITestComponent component, CancellationToken ct = default);
    Task<TestResult> RunScenarioAsync(ITestComponent scenario, IEnumerable<FeatureFlagState> flagStates, CancellationToken ct = default);
}
