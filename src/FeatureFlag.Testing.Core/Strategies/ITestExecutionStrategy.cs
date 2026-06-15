using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Strategies;

/// <summary>
/// Strategy pattern (GoF) — decouples how tests are executed
/// (sequential, parallel, matrix) from the runner logic.
/// </summary>
public interface ITestExecutionStrategy
{
    string StrategyName { get; }

    Task<IEnumerable<TestResult>> ExecuteAsync(
        IReadOnlyList<ITestComponent> components,
        TestContext context,
        CancellationToken ct = default);
}
