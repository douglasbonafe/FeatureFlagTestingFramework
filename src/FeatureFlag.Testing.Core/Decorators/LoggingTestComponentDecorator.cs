using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;
using Microsoft.Extensions.Logging;

namespace FeatureFlag.Testing.Core.Decorators;

/// <summary>
/// Logs each result of the wrapped component: Information for passes, Warning otherwise.
/// </summary>
public sealed class LoggingTestComponentDecorator : TestComponentDecorator
{
    private readonly ILogger _logger;

    public LoggingTestComponentDecorator(ITestComponent inner, ILogger logger)
        : base(inner)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override async Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context)
    {
        var results = (await Inner.ExecuteAsync(context)).ToList();

        foreach (var result in results)
        {
            var flags = result.FlagStates.Count > 0 ? " " + string.Join(" ", result.FlagStates) : string.Empty;
            if (result.IsSuccess)
                _logger.LogInformation("[PASS] {Name}{Flags}", result.ScenarioName, flags);
            else
                _logger.LogWarning("[{Status}] {Name}{Flags}: {Error}", result.Status, result.ScenarioName, flags, result.ErrorMessage);
        }

        return results;
    }
}
