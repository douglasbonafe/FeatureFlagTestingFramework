using FeatureFlag.Testing.Core.Builders;
using FeatureFlag.Testing.Core.Models;
using Xunit;

namespace FeatureFlag.Testing.Core.Tests;

public sealed class TestScenarioBuilderTests
{
    [Fact]
    public void Build_WithAllRequiredFields_ReturnsScenario()
    {
        var scenario = TestScenarioBuilder.Create()
            .WithName("My Scenario")
            .WithBody(_ => Task.CompletedTask)
            .Build();

        Assert.NotNull(scenario);
        Assert.Equal("My Scenario", scenario.Name);
        Assert.NotEmpty(scenario.Id);
    }

    [Fact]
    public void Build_WithoutName_ThrowsInvalidOperation()
    {
        var builder = TestScenarioBuilder.Create()
            .WithBody(_ => Task.CompletedTask);

        var ex = Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Contains("name", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_WithoutBody_ThrowsInvalidOperation()
    {
        var builder = TestScenarioBuilder.Create()
            .WithName("No Body");

        var ex = Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Contains("body", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WhenFlagEnabled_AddsCorrectState()
    {
        var scenario = TestScenarioBuilder.Create()
            .WithName("Flag ON")
            .WithBody(_ => Task.CompletedTask)
            .WhenFlagEnabled("my-flag")
            .Build();

        Assert.Single(scenario.RequiredFlagStates);
        var state = scenario.RequiredFlagStates[0];
        Assert.Equal("my-flag", state.FlagKey);
        Assert.True(state.IsEnabled);
    }

    [Fact]
    public void WhenFlagDisabled_AddsCorrectState()
    {
        var scenario = TestScenarioBuilder.Create()
            .WithName("Flag OFF")
            .WithBody(_ => Task.CompletedTask)
            .WhenFlagDisabled("my-flag")
            .Build();

        Assert.Single(scenario.RequiredFlagStates);
        var state = scenario.RequiredFlagStates[0];
        Assert.Equal("my-flag", state.FlagKey);
        Assert.False(state.IsEnabled);
    }
}
