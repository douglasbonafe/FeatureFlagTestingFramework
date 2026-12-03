using FeatureFlag.Testing.Core.Interfaces;

namespace FeatureFlag.Testing.Sample;

public sealed record CartLine(string Sku, decimal UnitPrice, int Quantity);

public sealed record CheckoutQuote(decimal Subtotal, decimal Shipping, decimal Total, string PaymentProcessor);

/// <summary>
/// System under test: an online store's checkout pricing, driven by two flags.
/// <list type="bullet">
/// <item><c>checkout-v2</c> on: free shipping from 50.00, otherwise 4.99. Off (legacy): flat 5.99.</item>
/// <item><c>payment-routing</c> on with variant "adyen": route to Adyen; anything else: Stripe.</item>
/// </list>
/// It reads flags from <see cref="IFeatureFlagProvider"/> on every call, the way production
/// code reads them from the flag service.
/// </summary>
public sealed class CheckoutService
{
    public const string CheckoutV2 = "checkout-v2";
    public const string PaymentRouting = "payment-routing";

    public const decimal FreeShippingThreshold = 50.00m;
    public const decimal V2Shipping = 4.99m;
    public const decimal LegacyShipping = 5.99m;

    private readonly IFeatureFlagProvider _flags;

    public CheckoutService(IFeatureFlagProvider flags) => _flags = flags;

    public async Task<CheckoutQuote> QuoteAsync(IReadOnlyList<CartLine> cart, CancellationToken ct = default)
    {
        if (cart.Count == 0)
            throw new ArgumentException("Cart is empty.", nameof(cart));
        if (cart.Any(l => l.Quantity <= 0 || l.UnitPrice < 0))
            throw new ArgumentException("Quantities must be positive and prices non-negative.", nameof(cart));

        var subtotal = cart.Sum(l => l.UnitPrice * l.Quantity);

        var v2 = (await _flags.GetFlagStateAsync(CheckoutV2, ct)).IsEnabled;
        var shipping = v2
            ? (subtotal >= FreeShippingThreshold ? 0m : V2Shipping)
            : LegacyShipping;

        var routing = await _flags.GetFlagStateAsync(PaymentRouting, ct);
        var processor = routing.IsEnabled && routing.Variant == "adyen" ? "Adyen" : "Stripe";

        return new CheckoutQuote(subtotal, shipping, subtotal + shipping, processor);
    }
}
