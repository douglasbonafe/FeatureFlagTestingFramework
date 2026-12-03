using FeatureFlag.Testing.Core.Builders;
using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;
using static FeatureFlag.Testing.Tests.Flags;

namespace FeatureFlag.Testing.Tests;

public sealed class TestScenarioTests
{
    [Fact]
    public async Task Body_sees_pinned_flags_on_the_provider_and_they_are_restored_afterwards()
    {
        var provider = new RecordingProvider(Off("checkout-v2"));
        bool? enabledDuringBody = null;

        var scenario = TestScenarioBuilder.Create()
            .WithName("reads provider")
            .WhenFlagEnabled("checkout-v2")
            .WithBody(async ctx => enabledDuringBody = (await provider.GetFlagStateAsync("checkout-v2")).IsEnabled)
            .Build();

        var result = (await scenario.ExecuteAsync(new TestContext("root", [], default, provider))).Single();

        Assert.Equal(TestStatus.Passed, result.Status);
        Assert.True(enabledDuringBody);
        Assert.False((await provider.GetFlagStateAsync("checkout-v2")).IsEnabled);
        Assert.Empty(provider.OverriddenKeys);
        Assert.Equal(["override [checkout-v2=on]", "restore checkout-v2"], provider.Calls);
    }

    [Fact]
    public async Task Scenario_pin_wins_over_inherited_context_flag()
    {
        var scenario = TestScenarioBuilder.Create()
            .WithName("pin")
            .WhenFlagDisabled("search-v3")
            .WithBody(ctx => TestAssert.FlagIsDisabled(ctx, "search-v3"))
            .Build();

        var context = new TestContext("root", [On("search-v3"), On("dark-mode")]);
        var result = (await scenario.ExecuteAsync(context)).Single();

        Assert.Equal(TestStatus.Passed, result.Status);
        Assert.Equal(new[] { Off("search-v3"), On("dark-mode") }.OrderBy(f => f.FlagKey),
                     result.FlagStates.OrderBy(f => f.FlagKey));
    }

    [Fact]
    public async Task Failed_assertion_is_Failed_and_flags_are_still_restored()
    {
        var provider = new RecordingProvider(Off("checkout-v2"));
        var scenario = TestScenarioBuilder.Create()
            .WithName("fails")
            .WhenFlagEnabled("checkout-v2")
            .WithBody(_ => TestAssert.AreEqual(0m, 4.99m, "shipping"))
            .Build();

        var result = (await scenario.ExecuteAsync(new TestContext("root", [], default, provider))).Single();

        Assert.Equal(TestStatus.Failed, result.Status);
        Assert.Equal("shipping", result.ErrorMessage);
        Assert.Empty(provider.OverriddenKeys);
    }

    [Fact]
    public async Task Unexpected_exception_is_Error_not_Failed_and_flags_are_still_restored()
    {
        var provider = new RecordingProvider(Off("checkout-v2"));
        var scenario = TestScenarioBuilder.Create()
            .WithName("throws")
            .WhenFlagEnabled("checkout-v2")
            .WithBody(_ => throw new TimeoutException("payments sandbox timed out"))
            .Build();

        var result = (await scenario.ExecuteAsync(new TestContext("root", [], default, provider))).Single();

        Assert.Equal(TestStatus.Error, result.Status);
        Assert.IsType<TimeoutException>(result.Exception);
        Assert.Empty(provider.OverriddenKeys);
    }

    [Fact]
    public async Task Failed_cleanup_turns_a_passing_scenario_into_an_Error()
    {
        var provider = new RecordingProvider(Off("a"), Off("b")) { FailRestoreOf = "a" };
        var scenario = TestScenarioBuilder.Create()
            .WithName("leaky")
            .WhenFlagEnabled("a")
            .WhenFlagEnabled("b")
            .WithBody(_ => { })
            .Build();

        var result = (await scenario.ExecuteAsync(new TestContext("root", [], default, provider))).Single();

        Assert.Equal(TestStatus.Error, result.Status);
        Assert.Contains("Flag cleanup failed", result.ErrorMessage);
        Assert.Contains("restore of a", result.ErrorMessage);
        // b is restored (LIFO, first) even though a's restore throws afterwards.
        Assert.Equal(["override [a=on]", "override [b=on]", "restore b", "restore a"], provider.Calls);
    }

    [Fact]
    public async Task Unmet_precondition_skips_without_touching_the_provider()
    {
        var provider = new RecordingProvider(Off("a"));
        var ran = false;
        var scenario = TestScenarioBuilder.Create()
            .WithName("guarded")
            .WhenFlagEnabled("a")
            .WithPrecondition(ctx => ctx.GetVariant("a") == "beta")
            .WithBody(_ => ran = true)
            .Build();

        var result = (await scenario.ExecuteAsync(new TestContext("root", [], default, provider))).Single();

        Assert.Equal(TestStatus.Skipped, result.Status);
        Assert.False(ran);
        Assert.Empty(provider.Calls);
    }

    [Fact]
    public async Task Logs_written_through_the_context_end_up_in_the_result()
    {
        var scenario = TestScenarioBuilder.Create()
            .WithName("logs")
            .WithBody(ctx => { ctx.Log("quote requested"); ctx.Log("quote ok"); })
            .Build();

        var result = (await scenario.ExecuteAsync(new TestContext("root", []))).Single();

        Assert.Equal(["quote requested", "quote ok"], result.Logs);
    }
}
