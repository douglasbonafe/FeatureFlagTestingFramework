using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Strategies;

/// <summary>
/// Runs components concurrently up to a configurable degree of parallelism.
/// Best for stateless I/O-bound scenarios.
/// </summary>
public sealed class ParallelExecutionStrategy : ITestExecutionStrategy
{
    private readonly int _maxDegreeOfParallelism;

    public string StrategyName => "Parallel";

    public ParallelExecutionStrategy(int maxDegreeOfParallelism = 4)
    {
        if (maxDegreeOfParallelism < 1)
            throw new ArgumentOutOfRangeException(nameof(maxDegreeOfParallelism));

        _maxDegreeOfParallelism = maxDegreeOfParallelism;
    }

    public async Task<IEnumerable<TestResult>> ExecuteAsync(
        IReadOnlyList<ITestComponent> components,
        TestContext context,
        CancellationToken ct = default)
    {
        using var semaphore = new SemaphoreSlim(_maxDegreeOfParallelism);
        var tasks = components.Select(async component =>
        {
            await semaphore.WaitAsync(ct);
            try
            {
                ct.ThrowIfCancellationRequested();
                return await component.ExecuteAsync(context);
            }
            finally
            {
                semaphore.Release();
            }
        });

        var nestedResults = await Task.WhenAll(tasks);
        return nestedResults.SelectMany(r => r);
    }
}
