using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Strategies;

/// <summary>
/// Runs every component once per flag combination ("row") of the matrix.
/// Row flags are layered over the incoming context; flags a scenario pins itself still win.
/// Use <see cref="CartesianProduct"/> to build all combinations of several flags.
/// </summary>
public sealed class FlagMatrixExecutionStrategy : ITestExecutionStrategy
{
    private readonly List<IReadOnlyList<FeatureFlagState>> _matrix;

    public string StrategyName => "FlagMatrix";

    public IReadOnlyList<IReadOnlyList<FeatureFlagState>> Matrix => _matrix;

    public FlagMatrixExecutionStrategy(IEnumerable<IEnumerable<FeatureFlagState>> matrix)
    {
        _matrix = matrix.Select(row => (IReadOnlyList<FeatureFlagState>)row.ToList()).ToList();
        if (_matrix.Count == 0)
            throw new ArgumentException("The flag matrix must contain at least one row.", nameof(matrix));
    }

    /// <summary>
    /// All combinations of the given per-flag options, e.g. two flags with two options each
    /// produce four rows. Order is stable: the first flag varies slowest.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<FeatureFlagState>> CartesianProduct(
        params IReadOnlyList<FeatureFlagState>[] optionsPerFlag)
    {
        IEnumerable<IReadOnlyList<FeatureFlagState>> rows = [Array.Empty<FeatureFlagState>()];

        foreach (var options in optionsPerFlag)
        {
            if (options.Count == 0)
                throw new ArgumentException("Every flag needs at least one option.", nameof(optionsPerFlag));

            var current = options;
            rows = rows.SelectMany(row => current.Select(option => (IReadOnlyList<FeatureFlagState>)[.. row, option])).ToList();
        }

        return rows.ToList();
    }

    public async Task<IEnumerable<TestResult>> ExecuteAsync(
        IReadOnlyList<ITestComponent> components,
        TestContext context,
        CancellationToken ct = default)
    {
        var results = new List<TestResult>();

        for (var i = 0; i < _matrix.Count; i++)
        {
            var rowContext = context.WithFlags($"{context.ScenarioId}#row{i}", _matrix[i]);

            foreach (var component in components)
            {
                ct.ThrowIfCancellationRequested();
                results.AddRange(await component.ExecuteAsync(rowContext));
            }
        }

        return results;
    }
}
