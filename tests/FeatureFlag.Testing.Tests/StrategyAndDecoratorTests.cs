using FeatureFlag.Testing.Core.Builders;
using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Decorators;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Strategies;
using static FeatureFlag.Testing.Tests.Flags;

namespace FeatureFlag.Testing.Tests;

public sealed class StrategyAndDecoratorTests
{
    [Fact]
    public void CartesianProduct_yields_every_combination_first_flag_slowest()
    {
        var rows = FlagMatrixExecutionStrategy.CartesianProduct(
            [On("a"), Off("a")],
            [On("b"), Off("b"), On("b", "beta")]);

        Assert.Equal(6, rows.Count);
        Assert.Equal([On("a"), On("b")], rows[0]);
        Assert.Equal([On("a"), On("b", "beta")], rows[2]);
        Assert.Equal([Off("a"), On("b")], rows[3]);
        Assert.Equal(6, rows.Select(r => string.Join(",", r)).Distinct().Count());
    }

    [Fact]
    public async Task Matrix_runs_each_component_once_per_row_and_scenario_pins_still_win()
    {
        var seen = new List<string>();
        var free = TestScenarioBuilder.Create().WithName("free")
            .WithBody(ctx => seen.Add($"free a={ctx.IsFlagEnabled("a")} b={ctx.IsFlagEnabled("b")}")).Build();
        var pinned = TestScenarioBuilder.Create().WithName("pinned").WhenFlagEnabled("b")
            .WithBody(ctx => seen.Add($"pinned a={ctx.IsFlagEnabled("a")} b={ctx.IsFlagEnabled("b")}")).Build();

        var strategy = new FlagMatrixExecutionStrategy([[On("a"), Off("b")], [Off("a"), Off("b")]]);
        var results = (await strategy.ExecuteAsync([free, pinned], new TestContext("root", []))).ToList();

        Assert.Equal(
            ["free a=True b=False", "pinned a=True b=True", "free a=False b=False", "pinned a=False b=True"],
            seen);
        Assert.Equal(4, results.Count);
        Assert.Contains(Off("a"), results[3].FlagStates);
    }

    [Fact]
    public void Matrix_requires_at_least_one_row()
    {
        Assert.Throws<ArgumentException>(() => new FlagMatrixExecutionStrategy([]));
    }

    [Fact]
    public async Task Retry_stops_at_first_pass_and_reports_attempts()
    {
        var inner = new ScriptedComponent(TestStatus.Failed, TestStatus.Error, TestStatus.Passed, TestStatus.Failed);
        var retry = new RetryTestComponentDecorator(inner, maxAttempts: 5, delay: TimeSpan.Zero);

        var result = (await retry.ExecuteAsync(new TestContext("r", []))).Single();

        Assert.Equal(TestStatus.Passed, result.Status);
        Assert.Equal(3, inner.Calls);
        Assert.Equal(3, retry.AttemptsMade);
    }

    [Fact]
    public async Task Retry_gives_up_after_max_attempts_and_returns_the_last_failure()
    {
        var inner = new ScriptedComponent(TestStatus.Failed);
        var retry = new RetryTestComponentDecorator(inner, maxAttempts: 3, delay: TimeSpan.Zero);

        var result = (await retry.ExecuteAsync(new TestContext("r", []))).Single();

        Assert.Equal(TestStatus.Failed, result.Status);
        Assert.Equal("failed on call 3", result.ErrorMessage);
        Assert.Equal(3, inner.Calls);
    }

    [Fact]
    public async Task Retry_does_not_rerun_a_skip()
    {
        var inner = new ScriptedComponent(TestStatus.Skipped);
        var retry = new RetryTestComponentDecorator(inner, maxAttempts: 3, delay: TimeSpan.Zero);

        await retry.ExecuteAsync(new TestContext("r", []));

        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public void Retry_rejects_zero_attempts()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetryTestComponentDecorator(new ScriptedComponent(TestStatus.Passed), 0));
    }

    [Fact]
    public void ComponentTree_collects_flags_through_suites_and_decorators()
    {
        var suite = TestSuiteBuilder.Create().WithName("root")
            .AddScenario(s => s.WithName("a").WhenFlagEnabled("checkout-v2").WithBody(_ => { }))
            .Add(new RetryTestComponentDecorator(
                TestScenarioBuilder.Create().WithName("b").WhenFlagVariant("payment-routing", "adyen").WithBody(_ => { }).Build()))
            .AddSuite(b => b.WithName("nested").AddScenario(s => s.WithName("c").WhenFlagDisabled("CHECKOUT-V2").WithBody(_ => { })))
            .Build();

        Assert.Equal(["checkout-v2", "payment-routing"], ComponentTree.RequiredFlagKeys(suite).Order(StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void Suite_pass_rate_ignores_skipped_scenarios()
    {
        var results = new[]
        {
            TestResult.Pass("1", "1", TimeSpan.Zero, [], []),
            TestResult.Pass("2", "2", TimeSpan.Zero, [], []),
            TestResult.Fail("3", "3", TimeSpan.Zero, [], [], "x"),
            TestResult.Skip("4", "4", [], "skip"),
        };
        var suite = new TestSuiteResult("s", results, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

        Assert.Equal(200.0 / 3, suite.PassRate, precision: 6);
        Assert.False(suite.IsSuccess);
        Assert.Equal(["3"], suite.GetFailed().Select(r => r.ScenarioId));
    }

    [Fact]
    public void Suite_with_only_skips_is_successful_with_zero_pass_rate()
    {
        var suite = new TestSuiteResult("s", [TestResult.Skip("1", "1", [], "x")], DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
        Assert.True(suite.IsSuccess);
        Assert.Equal(0, suite.PassRate);
    }
}
