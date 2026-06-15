using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Composite;

/// <summary>
/// Composite pattern (GoF) — common interface for both leaf (TestScenario)
/// and composite (TestSuite) nodes.
/// </summary>
public interface ITestComponent
{
    string Id { get; }
    string Name { get; }
    string? Description { get; }
    IReadOnlyList<FeatureFlagState> RequiredFlagStates { get; }

    Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context);
    bool ShouldExecute(TestContext context);
}
