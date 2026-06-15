using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Observers;
using FeatureFlag.Testing.Core.Strategies;

namespace FeatureFlag.Testing.Core.Abstractions;

/// <summary>
/// Template Method (GoF) — defines the invariant skeleton of a test run.
/// Subclasses override hook methods to customise setup, teardown and strategy selection.
/// </summary>
public abstract class AbstractTestRunner : ITestRunner
{
    protected readonly TestEventBus EventBus;

    protected AbstractTestRunner(TestEventBus eventBus)
    {
        EventBus = eventBus;
    }

    // ── Template Method ────────────────────────────────────────────
    public async Task<TestSuiteResult> RunAsync(ITestComponent component, CancellationToken ct = default)
    {
        await OnBeforeRunAsync(component, ct);
        await EventBus.OnSuiteStartedAsync(component.Name);

        var startedAt = DateTimeOffset.UtcNow;
        var context = CreateContext(component, ct);
        var strategy = SelectStrategy(component);

        var components = Flatten(component);
        var results = await strategy.ExecuteAsync(components, context, ct);
        var resultList = results.ToList();

        var suiteResult = new TestSuiteResult(component.Name, resultList, startedAt, DateTimeOffset.UtcNow);

        await EventBus.OnSuiteCompletedAsync(suiteResult);
        await OnAfterRunAsync(suiteResult, ct);

        return suiteResult;
    }

    public async Task<TestResult> RunScenarioAsync(
        ITestComponent scenario,
        IEnumerable<FeatureFlagState> flagStates,
        CancellationToken ct = default)
    {
        var context = new TestContext(scenario.Id, flagStates, ct);

        await EventBus.OnScenarioStartedAsync(scenario.Id, scenario.Name, scenario.RequiredFlagStates);
        var results = (await scenario.ExecuteAsync(context)).ToList();
        var result = results.FirstOrDefault()
            ?? TestResult.Skip(scenario.Id, scenario.Name, [], "No result produced");

        await EventBus.OnScenarioCompletedAsync(result);
        return result;
    }

    // ── Hooks (overridable by subclasses) ──────────────────────────
    protected virtual Task OnBeforeRunAsync(ITestComponent root, CancellationToken ct) => Task.CompletedTask;
    protected virtual Task OnAfterRunAsync(TestSuiteResult result, CancellationToken ct) => Task.CompletedTask;

    protected virtual TestContext CreateContext(ITestComponent component, CancellationToken ct) =>
        new(component.Id, component.RequiredFlagStates, ct);

    protected virtual ITestExecutionStrategy SelectStrategy(ITestComponent component) =>
        new SequentialExecutionStrategy();

    // ── Helper ─────────────────────────────────────────────────────
    private static IReadOnlyList<ITestComponent> Flatten(ITestComponent component)
    {
        if (component is TestSuite suite)
            return suite.Children;

        return [component];
    }
}
