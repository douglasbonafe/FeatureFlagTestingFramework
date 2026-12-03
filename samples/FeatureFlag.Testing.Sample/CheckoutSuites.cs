using FeatureFlag.Testing.Core.Builders;
using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Providers;
using FeatureFlag.Testing.Core.Strategies;

namespace FeatureFlag.Testing.Sample;

/// <summary>
/// Feature-flag test suites for <see cref="CheckoutService"/>. Each scenario pins the flags it
/// needs; the runner applies them to the provider the service reads from and restores them after.
/// </summary>
public static class CheckoutSuites
{
    /// <summary>Production-like flag configuration: v2 checkout live, payment routing off.</summary>
    public static InMemoryFeatureFlagProvider CreateProvider() => new(
    [
        FeatureFlagState.Enabled(CheckoutService.CheckoutV2),
        FeatureFlagState.Disabled(CheckoutService.PaymentRouting),
    ]);

    private static readonly CartLine Mug = new("MUG-001", 12.50m, 4);         // 50.00
    private static readonly CartLine Tee = new("TEE-042", 24.99m, 2);         // 49.98
    private static readonly CartLine Jacket = new("JKT-007", 120.00m, 1);     // 120.00

    public static TestSuite Pricing(CheckoutService checkout) => TestSuiteBuilder.Create()
        .WithId("checkout-pricing")
        .WithName("Checkout pricing")
        .AddScenario(s => s
            .WithName("v2: cart at exactly 50.00 ships free")
            .WhenFlagEnabled(CheckoutService.CheckoutV2)
            .WithBody(async ctx =>
            {
                var quote = await checkout.QuoteAsync([Mug], ctx.CancellationToken);
                ctx.Log($"quote {quote}");
                TestAssert.AreEqual(0m, quote.Shipping, "Shipping at the 50.00 threshold");
                TestAssert.AreEqual(50.00m, quote.Total);
            }))
        .AddScenario(s => s
            .WithName("v2: cart one cent below threshold pays 4.99")
            .WhenFlagEnabled(CheckoutService.CheckoutV2)
            .WithBody(async ctx =>
            {
                var quote = await checkout.QuoteAsync([Tee], ctx.CancellationToken);
                TestAssert.AreEqual(4.99m, quote.Shipping, "Shipping below threshold");
                TestAssert.AreEqual(54.97m, quote.Total);
            }))
        .AddScenario(s => s
            .WithName("legacy: flat 5.99 shipping even on large carts")
            .WhenFlagDisabled(CheckoutService.CheckoutV2)
            .WithBody(async ctx =>
            {
                var quote = await checkout.QuoteAsync([Jacket], ctx.CancellationToken);
                TestAssert.AreEqual(5.99m, quote.Shipping, "Legacy shipping");
                TestAssert.AreEqual(125.99m, quote.Total);
            }))
        .AddScenario(s => s
            .WithName("payment routing: adyen variant routes to Adyen")
            .WhenFlagVariant(CheckoutService.PaymentRouting, "adyen")
            .WithBody(async ctx =>
            {
                var quote = await checkout.QuoteAsync([Mug], ctx.CancellationToken);
                TestAssert.AreEqual("Adyen", quote.PaymentProcessor);
            }))
        .AddScenario(s => s
            .WithName("payment routing off: defaults to Stripe")
            .WhenFlagDisabled(CheckoutService.PaymentRouting)
            .WithBody(async ctx =>
            {
                var quote = await checkout.QuoteAsync([Mug], ctx.CancellationToken);
                TestAssert.AreEqual("Stripe", quote.PaymentProcessor);
            }))
        .Build();

    /// <summary>
    /// Invariants that must hold under every flag combination; run with <see cref="Matrix"/>.
    /// </summary>
    public static TestSuite Invariants(CheckoutService checkout) => TestSuiteBuilder.Create()
        .WithId("checkout-invariants")
        .WithName("Checkout invariants")
        .AddScenario(s => s
            .WithName("total = subtotal + shipping, shipping within 0..5.99")
            .WithBody(async ctx =>
            {
                foreach (var cart in new[] { new[] { Mug }, new[] { Tee }, new[] { Jacket, Tee } })
                {
                    var q = await checkout.QuoteAsync(cart, ctx.CancellationToken);
                    TestAssert.AreEqual(q.Subtotal + q.Shipping, q.Total, $"Total for {q.Subtotal}");
                    TestAssert.IsTrue(q.Shipping is >= 0m and <= CheckoutService.LegacyShipping,
                        $"Shipping {q.Shipping} out of range");
                }
            }))
        .AddScenario(s => s
            .WithName("empty cart is rejected")
            .WithBody(async ctx =>
                await TestAssert.ThrowsAsync<ArgumentException>(() => checkout.QuoteAsync([], ctx.CancellationToken))))
        .Build();

    /// <summary>checkout-v2 on/off × payment-routing off/adyen = 4 rows.</summary>
    public static FlagMatrixExecutionStrategy Matrix() => new(FlagMatrixExecutionStrategy.CartesianProduct(
        [FeatureFlagState.Enabled(CheckoutService.CheckoutV2), FeatureFlagState.Disabled(CheckoutService.CheckoutV2)],
        [FeatureFlagState.Disabled(CheckoutService.PaymentRouting), FeatureFlagState.Enabled(CheckoutService.PaymentRouting, "adyen")]));
}
