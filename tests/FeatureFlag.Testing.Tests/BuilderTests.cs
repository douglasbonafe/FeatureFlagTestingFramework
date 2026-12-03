using FeatureFlag.Testing.Core.Builders;
using static FeatureFlag.Testing.Tests.Flags;

namespace FeatureFlag.Testing.Tests;

public sealed class BuilderTests
{
    [Fact]
    public void Pinning_the_same_flag_twice_keeps_only_the_last_state()
    {
        var scenario = TestScenarioBuilder.Create()
            .WithName("x")
            .WhenFlagEnabled("Checkout-V2")
            .WhenFlagDisabled("checkout-v2")
            .WithBody(_ => { })
            .Build();

        Assert.Equal([Off("checkout-v2")], scenario.RequiredFlagStates);
    }

    [Fact]
    public void Default_id_is_a_deterministic_slug_of_the_name()
    {
        var scenario = TestScenarioBuilder.Create().WithName("v2: Free shipping!").WithBody(_ => { }).Build();
        Assert.Equal("v2--free-shipping", scenario.Id);
    }

    [Theory]
    [InlineData(null, true, "name")]
    [InlineData("   ", true, "name")]
    [InlineData("ok", false, "body")]
    public void Build_rejects_missing_name_or_body(string? name, bool withBody, string expectedWord)
    {
        var builder = TestScenarioBuilder.Create();
        if (name is not null) builder.WithName(name);
        if (withBody) builder.WithBody(_ => { });

        var ex = Assert.Throws<InvalidOperationException>(builder.Build);
        Assert.Contains(expectedWord, ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Suite_builder_rejects_duplicate_child_ids()
    {
        var builder = TestSuiteBuilder.Create()
            .WithName("Suite")
            .AddScenario(s => s.WithName("Same name").WithBody(_ => { }))
            .AddScenario(s => s.WithName("Same name").WithBody(_ => { }));

        var ex = Assert.Throws<InvalidOperationException>(builder.Build);
        Assert.Contains("same-name", ex.Message);
    }

    [Fact]
    public void Suite_keeps_children_in_insertion_order_including_nested_suites()
    {
        var suite = TestSuiteBuilder.Create()
            .WithName("Root")
            .AddScenario(s => s.WithName("first").WithBody(_ => { }))
            .AddSuite(b => b.WithName("Nested").AddScenario(s => s.WithName("inner").WithBody(_ => { })))
            .AddScenario(s => s.WithName("last").WithBody(_ => { }))
            .Build();

        Assert.Equal(["first", "nested", "last"], suite.Children.Select(c => c.Id));
    }
}
