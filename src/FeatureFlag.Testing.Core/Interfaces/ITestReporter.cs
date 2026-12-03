using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Interfaces;

/// <summary>
/// Writes a finished suite result to some output medium (console, JSON lines, HTML...).
/// </summary>
public interface ITestReporter
{
    Task ReportSuiteResultAsync(TestSuiteResult suiteResult, CancellationToken ct = default);
}
