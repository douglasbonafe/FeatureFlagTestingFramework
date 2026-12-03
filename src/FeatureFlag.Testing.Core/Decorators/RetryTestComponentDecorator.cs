using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;
using Microsoft.Extensions.Logging;

namespace FeatureFlag.Testing.Core.Decorators;

/// <summary>
/// Retries a component while any of its results is not a pass, up to <c>maxAttempts</c> runs.
/// Skipped results are not retried (a skip is a decision, not a failure).
/// Use sparingly: retries hide flakiness, they do not fix it.
/// </summary>
public sealed class RetryTestComponentDecorator : TestComponentDecorator
{
    private readonly int _maxAttempts;
    private readonly TimeSpan _delay;
    private readonly ILogger? _logger;

    public RetryTestComponentDecorator(
        ITestComponent inner,
        int maxAttempts = 3,
        TimeSpan? delay = null,
        ILogger? logger = null)
        : base(inner)
    {
        if (maxAttempts < 1) throw new ArgumentOutOfRangeException(nameof(maxAttempts));
        _maxAttempts = maxAttempts;
        _delay = delay ?? TimeSpan.FromMilliseconds(500);
        _logger = logger;
    }

    public int AttemptsMade { get; private set; }

    public override async Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context)
    {
        List<TestResult> results = [];
        AttemptsMade = 0;

        for (var attempt = 1; attempt <= _maxAttempts; attempt++)
        {
            AttemptsMade = attempt;
            results = (await Inner.ExecuteAsync(context)).ToList();

            if (results.All(r => r.Status is TestStatus.Passed or TestStatus.Skipped))
                return results;

            if (attempt < _maxAttempts)
            {
                _logger?.LogWarning("Attempt {Attempt}/{Max} failed for [{Name}], retrying in {Delay}ms",
                    attempt, _maxAttempts, Name, _delay.TotalMilliseconds);
                await Task.Delay(_delay, context.CancellationToken);
            }
        }

        return results;
    }
}
