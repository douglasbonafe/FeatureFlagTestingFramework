using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Observers;
using FeatureFlag.Testing.Core.Strategies;
using FeatureFlag.Testing.Runner;
using FeatureFlag.Testing.Sample;

namespace FeatureFlag.Testing.Tests;

/// <summary>End-to-end: the sample's flag suites against the sample checkout service.</summary>
public sealed class CheckoutSampleTests
{
    [Fact]
    public async Task Pricing_suite_passes_and_leaves_the_flag_configuration_untouched()
    {
        var provider = CheckoutSuites.CreateProvider();
        var before = await Snapshot(provider);

        var result = await new DefaultTestRunner(new TestEventBus(), provider, new SequentialExecutionStrategy())
            .RunAsync(CheckoutSuites.Pricing(new CheckoutService(provider)));

        Assert.True(result.IsSuccess, string.Join("\n", result.GetFailed().Select(r => $"{r.ScenarioName}: {r.ErrorMessage}")));
        Assert.Equal(5, result.PassedCount);
        Assert.Empty(provider.OverriddenKeys);
        Assert.Equal(before, await Snapshot(provider));
    }

    [Fact]
    public async Task Invariants_hold_for_all_four_flag_combinations()
    {
        var provider = CheckoutSuites.CreateProvider();

        var result = await new DefaultTestRunner(new TestEventBus(), provider, CheckoutSuites.Matrix())
            .RunAsync(CheckoutSuites.Invariants(new CheckoutService(provider)));

        Assert.True(result.IsSuccess, string.Join("\n", result.GetFailed().Select(r => $"{r.ScenarioName}: {r.ErrorMessage}")));
        Assert.Equal(8, result.TotalCount); // 2 scenarios x 4 rows
        var combos = result.Results.Select(r => string.Join(" ", r.FlagStates.OrderBy(f => f.FlagKey))).Distinct().ToList();
        Assert.Equal(4, combos.Count);
    }

    [Fact]
    public async Task A_pricing_regression_is_caught_by_the_suite()
    {
        // Broken flag source: checkout-v2 can never be turned on, so v2 pricing is never exercised.
        var provider = CheckoutSuites.CreateProvider();
        var stuck = new StuckFlagProvider(provider, CheckoutService.CheckoutV2);

        var result = await new DefaultTestRunner(new TestEventBus(), provider, new SequentialExecutionStrategy())
            .RunAsync(CheckoutSuites.Pricing(new CheckoutService(stuck)));

        Assert.Equal(
            ["v2: cart at exactly 50.00 ships free", "v2: cart one cent below threshold pays 4.99"],
            result.GetFailed().Select(r => r.ScenarioName));
    }

    [Theory]
    [InlineData(true, "adyen", "Adyen")]
    [InlineData(true, "stripe", "Stripe")]   // on, but a different variant
    [InlineData(true, null, "Stripe")]       // on without a variant
    [InlineData(false, null, "Stripe")]
    public async Task Payment_routing_needs_the_flag_on_and_the_adyen_variant(bool on, string? variant, string expected)
    {
        var routing = on
            ? FeatureFlagState.Enabled(CheckoutService.PaymentRouting, variant)
            : FeatureFlagState.Disabled(CheckoutService.PaymentRouting);
        var provider = new Core.Providers.InMemoryFeatureFlagProvider([FeatureFlagState.Disabled(CheckoutService.CheckoutV2), routing]);

        var quote = await new CheckoutService(provider).QuoteAsync([new CartLine("MUG-001", 12.50m, 1)]);

        Assert.Equal(expected, quote.PaymentProcessor);
        Assert.Equal(12.50m + CheckoutService.LegacyShipping, quote.Total);
    }

    private static async Task<string> Snapshot(Core.Interfaces.IFeatureFlagProvider provider)
    {
        var keys = (await provider.ListFlagKeysAsync()).Order();
        var states = new List<FeatureFlagState>();
        foreach (var key in keys) states.Add(await provider.GetFlagStateAsync(key));
        return string.Join(" ", states);
    }

    private sealed class StuckFlagProvider(Core.Interfaces.IFeatureFlagProvider inner, string stuckOff) : Core.Interfaces.IFeatureFlagProvider
    {
        public string ProviderId => inner.ProviderId;
        public Task OverrideFlagAsync(FeatureFlagState state, CancellationToken ct = default) => inner.OverrideFlagAsync(state, ct);
        public Task RemoveOverrideAsync(string flagKey, CancellationToken ct = default) => inner.RemoveOverrideAsync(flagKey, ct);
        public Task RemoveAllOverridesAsync(CancellationToken ct = default) => inner.RemoveAllOverridesAsync(ct);
        public Task<IReadOnlyList<string>> ListFlagKeysAsync(CancellationToken ct = default) => inner.ListFlagKeysAsync(ct);
        public Task<bool> IsHealthyAsync(CancellationToken ct = default) => inner.IsHealthyAsync(ct);

        public async Task<FeatureFlagState> GetFlagStateAsync(string flagKey, CancellationToken ct = default) =>
            flagKey == stuckOff ? FeatureFlagState.Disabled(flagKey) : await inner.GetFlagStateAsync(flagKey, ct);
    }
}
