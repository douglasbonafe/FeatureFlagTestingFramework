using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Strategies;

/// <summary>
/// Executes each component against every permutation of the supplied flag matrix.
/// Core strategy for regression coverage: ensures tests pass regardless of flag state.
/// </summary>
public sealed class FlagMatrixExecutionStrategy : ITestExecutionStrategy
{
    private readonly List<IReadOnlyList<FeatureFlagState>> _matrix;

    public string StrategyName => "FlagMatrix";

    /// <param name="matrix">
    /// Each inner list is one combination of flag states to test against.
    /// e.g. [ [flagA=on, flagB=off], [flagA=on, flagB=on] ]
    /// </param>
    public FlagMatrixExecutionStrategy(IEnumerable<IEnumerable<FeatureFlagState>> matrix)
    {
        _matrix = matrix.Select(row => (IReadOnlyList<FeatureFlagState>)row.ToList()).ToList();
    }

    public async Task<IEnumerable<TestResult>> ExecuteAsync(
        IReadOnlyList<ITestComponent> components,
        TestContext context,
        CancellationToken ct = default)
    {
        var results = new List<TestResult>();
        var combinationIndex = 0;

        foreach (var combination in _matrix)
        {
            ct.ThrowIfCancellationRequested();

            var matrixContext = new TestContext(
                $"{context.ScenarioId}_matrix_{combinationIndex++}",
                combination,
                context.CancellationToken);

            foreach (var component in components)
            {
                ct.ThrowIfCancellationRequested();
                var componentResults = await component.ExecuteAsync(matrixContext);
                results.AddRange(componentResults);
            }
        }

        return results;
    }
}
