using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Observers;
using FeatureFlag.Testing.Core.Strategies;

namespace FeatureFlag.Testing.Core.Abstractions;

/// <summary>
/// Template Method (GoF) — fixed run skeleton:
/// create context → OnBeforeRun → suite-started event → strategy executes the root's
/// children → one scenario-completed event per result → suite-completed event → OnAfterRun.
/// Subclasses customise the hooks, the provider and the strategy.
/// </summary>
public abstract class AbstractTestRunner : ITestRunner
{
    protected readonly TestEventBus EventBus;

    protected AbstractTestRunner(TestEventBus eventBus)
    {
        EventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
    }

    /// <summary>Provider whose flags are overridden around each scenario. Null = context-only flags.</summary>
    protected virtual IFeatureFlagProvider? FlagProvider => null;

    public Task<TestSuiteResult> RunAsync(ITestComponent component, CancellationToken ct = default) =>
        RunAsync(component, [], ct);

    public async Task<TestSuiteResult> RunAsync(
        ITestComponent component,
        IEnumerable<FeatureFlagState> baselineFlags,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(component);

        var context = new TestContext(component.Id, baselineFlags, ct, FlagProvider);
        await OnBeforeRunAsync(component, context, ct);
        await EventBus.OnSuiteStartedAsync(component.Name);

        var startedAt = DateTimeOffset.UtcNow;
        var strategy = SelectStrategy(component);
        IReadOnlyList<ITestComponent> children = component is TestSuite suite ? suite.Children : [component];

        var results = (await strategy.ExecuteAsync(children, context, ct)).ToList();

        foreach (var result in results)
            await EventBus.OnScenarioCompletedAsync(result);

        var suiteResult = new TestSuiteResult(component.Name, results, startedAt, DateTimeOffset.UtcNow);

        await EventBus.OnSuiteCompletedAsync(suiteResult);
        await OnAfterRunAsync(suiteResult, ct);

        return suiteResult;
    }

    protected virtual Task OnBeforeRunAsync(ITestComponent root, TestContext context, CancellationToken ct) => Task.CompletedTask;
    protected virtual Task OnAfterRunAsync(TestSuiteResult result, CancellationToken ct) => Task.CompletedTask;
    protected virtual ITestExecutionStrategy SelectStrategy(ITestComponent component) => new SequentialExecutionStrategy();
}
