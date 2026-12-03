using FeatureFlag.Testing.Core.Builders;
using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Observers;
using FeatureFlag.Testing.Core.Strategies;
using FeatureFlag.Testing.Runner;
using static FeatureFlag.Testing.Tests.Flags;

namespace FeatureFlag.Testing.Tests;

public sealed class RunnerTests
{
    private static TestSuite Suite() => TestSuiteBuilder.Create()
        .WithName("Checkout")
        .AddScenario(s => s.WithName("v2 on").WhenFlagEnabled("checkout-v2").WithBody(_ => { }))
        .AddScenario(s => s.WithName("v2 off").WhenFlagDisabled("checkout-v2").WithBody(_ => TestAssert.IsTrue(false, "boom")))
        .Build();

    [Fact]
    public async Task Run_publishes_events_in_order_and_reports_the_suite()
    {
        var provider = new RecordingProvider(Off("checkout-v2"));
        var bus = new TestEventBus();
        var observer = new RecordingObserver();
        bus.Subscribe(observer);
        var reporter = new CapturingReporter();

        var result = await new DefaultTestRunner(bus, provider, new SequentialExecutionStrategy(), [reporter])
            .RunAsync(Suite());

        Assert.Equal(
            ["suite-started Checkout", "scenario v2 on Passed", "scenario v2 off Failed", "suite-completed 1/2"],
            observer.Events);
        Assert.Same(result, Assert.Single(reporter.Reports));
        Assert.Empty(provider.OverriddenKeys);
    }

    [Fact]
    public async Task Unknown_flag_aborts_the_run_before_any_scenario_executes()
    {
        var provider = new RecordingProvider(Off("checkout-v2"));
        var ran = false;
        var suite = TestSuiteBuilder.Create().WithName("Typo")
            .AddScenario(s => s.WithName("ok").WhenFlagEnabled("checkout-v2").WithBody(_ => ran = true))
            .AddScenario(s => s.WithName("typo").WhenFlagEnabled("chekout-v2").WithBody(_ => ran = true))
            .Build();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new DefaultTestRunner(new TestEventBus(), provider, new SequentialExecutionStrategy()).RunAsync(suite));

        Assert.Contains("Unknown flag(s) for provider 'recording': chekout-v2", ex.Message);
        Assert.False(ran);
        Assert.DoesNotContain(provider.Calls, c => c.StartsWith("override"));
    }

    [Fact]
    public async Task Unhealthy_provider_aborts_and_flag_listing_is_never_reached()
    {
        var provider = new RecordingProvider(Off("checkout-v2")) { Healthy = false };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new DefaultTestRunner(new TestEventBus(), provider, new SequentialExecutionStrategy()).RunAsync(Suite()));

        Assert.Contains("not healthy", ex.Message);
        Assert.Equal(["health"], provider.Calls);
    }

    [Fact]
    public async Task Cancelled_token_fails_validation_before_contacting_the_provider()
    {
        var provider = new RecordingProvider(Off("checkout-v2"));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new DefaultTestRunner(new TestEventBus(), provider, new SequentialExecutionStrategy()).RunAsync(Suite(), cts.Token));

        Assert.Contains("cancelled", ex.Message);
        Assert.Empty(provider.Calls);
    }

    [Fact]
    public async Task Baseline_flags_reach_every_scenario_unless_pinned()
    {
        var provider = new RecordingProvider(Off("checkout-v2"), Off("dark-mode"));
        var seen = new List<string>();
        var suite = TestSuiteBuilder.Create().WithName("Baseline")
            .AddScenario(s => s.WithName("inherits").WithBody(async _ =>
                seen.Add($"dark-mode={(await provider.GetFlagStateAsync("dark-mode")).IsEnabled}")))
            .AddScenario(s => s.WithName("pins").WhenFlagDisabled("dark-mode").WithBody(async _ =>
                seen.Add($"dark-mode={(await provider.GetFlagStateAsync("dark-mode")).IsEnabled}")))
            .Build();

        await new DefaultTestRunner(new TestEventBus(), provider, new SequentialExecutionStrategy())
            .RunAsync(suite, [On("dark-mode")]);

        Assert.Equal(["dark-mode=True", "dark-mode=False"], seen);
        Assert.False((await provider.GetFlagStateAsync("dark-mode")).IsEnabled);
    }

    [Fact]
    public async Task Crashing_reporter_is_logged_and_does_not_hide_other_reporters_or_the_result()
    {
        var provider = new RecordingProvider(Off("checkout-v2"));
        var errors = new StringWriter();
        var capturing = new CapturingReporter();

        var result = await new DefaultTestRunner(new TestEventBus(), provider, new SequentialExecutionStrategy(),
                [new ThrowingReporter(), capturing], errors)
            .RunAsync(Suite());

        Assert.Equal(2, result.TotalCount);
        Assert.Single(capturing.Reports);
        Assert.Contains("ThrowingReporter' threw: disk full", errors.ToString());
    }
}
