using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;
using Microsoft.Extensions.Logging;

namespace FeatureFlag.Testing.Core.Decorators;

/// <summary>
/// Decorator that retries failed scenarios up to a maximum attempt count.
/// Useful for flaky integration tests against external flag services.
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

    public override async Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context)
    {
        IEnumerable<TestResult> lastResults = [];

        for (var attempt = 1; attempt <= _maxAttempts; attempt++)
        {
            lastResults = await Inner.ExecuteAsync(context);
            var resultList = lastResults.ToList();

            if (resultList.All(r => r.IsSuccess))
                return resultList;

            if (attempt < _maxAttempts)
            {
                _logger?.LogWarning("Attempt {Attempt}/{Max} failed for [{Name}], retrying in {Delay}ms...",
                    attempt, _maxAttempts, Name, _delay.TotalMilliseconds);
                await Task.Delay(_delay, context.CancellationToken);
            }

            lastResults = resultList;
        }

        return lastResults;
    }
}
