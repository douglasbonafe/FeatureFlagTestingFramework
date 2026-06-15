using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;
using Microsoft.Extensions.Logging;

namespace FeatureFlag.Testing.Core.Decorators;

/// <summary>
/// Decorator that logs scenario entry/exit with timing. Wraps any ITestComponent.
/// </summary>
public sealed class LoggingTestComponentDecorator : TestComponentDecorator
{
    private readonly ILogger _logger;

    public LoggingTestComponentDecorator(ITestComponent inner, ILogger logger)
        : base(inner)
    {
        _logger = logger;
    }

    public override async Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context)
    {
        var flags = string.Join(", ", Inner.RequiredFlagStates.Select(f => f.ToString()));
        _logger.LogInformation("Starting [{Name}] with flags [{Flags}]", Name, flags);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var results = (await Inner.ExecuteAsync(context)).ToList();
        sw.Stop();

        foreach (var result in results)
        {
            if (result.IsSuccess)
                _logger.LogInformation("[PASS] {Name} ({Duration}ms)", result.ScenarioName, sw.ElapsedMilliseconds);
            else
                _logger.LogWarning("[{Status}] {Name}: {Error}", result.Status, result.ScenarioName, result.ErrorMessage);
        }

        return results;
    }
}
