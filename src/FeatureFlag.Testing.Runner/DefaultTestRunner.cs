using FeatureFlag.Testing.Core.Abstractions;
using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Observers;
using FeatureFlag.Testing.Core.Strategies;

namespace FeatureFlag.Testing.Runner;

/// <summary>
/// Concrete runner that wires together health-checking, strategy selection,
/// and post-run reporting. Follows Template Method — lifecycle hooks are
/// already defined in AbstractTestRunner; this class fills them in.
/// </summary>
public sealed class DefaultTestRunner : AbstractTestRunner
{
    private readonly IFeatureFlagProvider _provider;
    private readonly ITestExecutionStrategy _strategy;
    private readonly IReadOnlyList<ITestReporter> _reporters;

    public DefaultTestRunner(
        TestEventBus eventBus,
        IFeatureFlagProvider provider,
        ITestExecutionStrategy strategy,
        IEnumerable<ITestReporter> reporters)
        : base(eventBus)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        _reporters = (reporters ?? []).ToList().AsReadOnly();
    }

    /// <summary>
    /// Pre-run hook: verifies the feature flag provider is reachable.
    /// Throws <see cref="InvalidOperationException"/> when the provider is unhealthy,
    /// preventing the suite from running against a broken backend.
    /// </summary>
    protected override async Task OnBeforeRunAsync(ITestComponent root, CancellationToken ct)
    {
        var healthy = await _provider.IsHealthyAsync(ct);

        if (!healthy)
            throw new InvalidOperationException(
                $"Feature flag provider '{_provider.ProviderId}' is not healthy. Aborting test run.");
    }

    /// <summary>
    /// Strategy selection hook: returns the injected strategy (Strategy pattern).
    /// </summary>
    protected override ITestExecutionStrategy SelectStrategy(ITestComponent component) => _strategy;

    /// <summary>
    /// Post-run hook: dispatches the aggregated suite result to every registered reporter.
    /// </summary>
    protected override async Task OnAfterRunAsync(TestSuiteResult result, CancellationToken ct)
    {
        foreach (var reporter in _reporters)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                await reporter.ReportSuiteResultAsync(result, ct);
            }
            catch (Exception ex)
            {
                // Reporters should never crash the test run; swallow and continue.
                Console.Error.WriteLine($"[DefaultTestRunner] Reporter '{reporter.GetType().Name}' threw: {ex.Message}");
            }
        }
    }
}
