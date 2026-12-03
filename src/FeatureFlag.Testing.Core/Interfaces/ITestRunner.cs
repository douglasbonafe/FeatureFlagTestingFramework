using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Interfaces;

/// <summary>
/// Runs a test component tree and aggregates the results.
/// </summary>
public interface ITestRunner
{
    /// <summary>Runs the component with no baseline flag states.</summary>
    Task<TestSuiteResult> RunAsync(ITestComponent component, CancellationToken ct = default);

    /// <summary>
    /// Runs the component with <paramref name="baselineFlags"/> applied to every scenario.
    /// Flags pinned by an individual scenario win over the baseline.
    /// </summary>
    Task<TestSuiteResult> RunAsync(
        ITestComponent component,
        IEnumerable<FeatureFlagState> baselineFlags,
        CancellationToken ct = default);
}
