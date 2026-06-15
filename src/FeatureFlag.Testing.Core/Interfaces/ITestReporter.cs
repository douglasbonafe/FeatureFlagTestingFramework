using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Interfaces;

/// <summary>
/// Writes test results to some output medium.
/// Follows OCP — new reporters extend this without modifying existing ones.
/// </summary>
public interface ITestReporter
{
    Task ReportScenarioResultAsync(TestResult result, CancellationToken ct = default);
    Task ReportSuiteResultAsync(TestSuiteResult suiteResult, CancellationToken ct = default);
}
