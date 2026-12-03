using FeatureFlag.Testing.Core.Abstractions;
using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Observers;
using FeatureFlag.Testing.Core.Strategies;
using FeatureFlag.Testing.Core.Validators;

namespace FeatureFlag.Testing.Runner;

/// <summary>
/// Runner wired to a real flag provider:
/// <list type="bullet">
/// <item>before the run, a validation chain checks cancellation, provider health and that
/// every pinned flag exists in the provider (fail fast instead of testing the wrong flag);</item>
/// <item>each scenario's flags are overridden on the provider and restored afterwards;</item>
/// <item>after the run, the suite result is sent to every reporter. A crashing reporter is
/// logged to stderr and never changes the test outcome.</item>
/// </list>
/// </summary>
public sealed class DefaultTestRunner : AbstractTestRunner
{
    private readonly IFeatureFlagProvider _provider;
    private readonly ITestExecutionStrategy _strategy;
    private readonly IReadOnlyList<ITestReporter> _reporters;
    private readonly TextWriter _errorOutput;

    public DefaultTestRunner(
        TestEventBus eventBus,
        IFeatureFlagProvider provider,
        ITestExecutionStrategy strategy,
        IEnumerable<ITestReporter>? reporters = null,
        TextWriter? errorOutput = null)
        : base(eventBus)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        _reporters = (reporters ?? []).ToList().AsReadOnly();
        _errorOutput = errorOutput ?? Console.Error;
    }

    protected override IFeatureFlagProvider FlagProvider => _provider;

    protected override ITestExecutionStrategy SelectStrategy(ITestComponent component) => _strategy;

    protected override async Task OnBeforeRunAsync(ITestComponent root, TestContext context, CancellationToken ct)
    {
        var chain = new CancellationValidationHandler();
        chain.SetNext(new ProviderHealthValidationHandler(_provider))
             .SetNext(new KnownFlagsValidationHandler(_provider, root));

        var validation = await chain.HandleAsync(context);
        if (!validation.IsValid)
            throw new InvalidOperationException($"Pre-run validation failed: {validation.Error}");
    }

    protected override async Task OnAfterRunAsync(TestSuiteResult result, CancellationToken ct)
    {
        foreach (var reporter in _reporters)
        {
            try
            {
                await reporter.ReportSuiteResultAsync(result, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await _errorOutput.WriteLineAsync($"[DefaultTestRunner] Reporter '{reporter.GetType().Name}' threw: {ex.Message}");
            }
        }
    }
}
