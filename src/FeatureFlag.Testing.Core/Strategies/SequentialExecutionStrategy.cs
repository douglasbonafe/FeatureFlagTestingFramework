using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Strategies;

/// <summary>
/// Runs components one after another. Safest for tests with shared state.
/// </summary>
public sealed class SequentialExecutionStrategy : ITestExecutionStrategy
{
    public string StrategyName => "Sequential";

    public async Task<IEnumerable<TestResult>> ExecuteAsync(
        IReadOnlyList<ITestComponent> components,
        TestContext context,
        CancellationToken ct = default)
    {
        var results = new List<TestResult>();

        foreach (var component in components)
        {
            ct.ThrowIfCancellationRequested();
            var componentResults = await component.ExecuteAsync(context);
            results.AddRange(componentResults);
        }

        return results;
    }
}
