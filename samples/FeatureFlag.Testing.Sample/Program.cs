using FeatureFlag.Testing.Core.Builders;
using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Observers;
using FeatureFlag.Testing.Core.Strategies;
using FeatureFlag.Testing.Reporting;
using FeatureFlag.Testing.Runner;

// ── Self-contained sample — no external Unleash instance required ──────────

Console.WriteLine("Feature Flag Testing Framework — Sample");
Console.WriteLine(new string('=', 45));

// 1. Build the test suite using the fluent builder API.
var suite = new TestSuiteBuilder()
    .WithId("sample-suite")
    .WithName("E-Commerce Feature Flag Suite")
    .AddScenario(
        TestScenarioBuilder.Create()
            .WithName("Checkout Flow - Flag ON")
            .WithDescription("Verifies the new checkout flow is reachable when the flag is enabled.")
            .WhenFlagEnabled("checkout-v2")
            .WithBody(ctx =>
            {
                TestAssert.FlagIsEnabled(ctx, "checkout-v2");
                Console.WriteLine("    -> New checkout flow is active.");
                return Task.CompletedTask;
            })
            .Build())
    .AddScenario(
        TestScenarioBuilder.Create()
            .WithName("Checkout Flow - Flag OFF")
            .WithDescription("Verifies the legacy checkout is used when the flag is disabled.")
            .WhenFlagDisabled("checkout-v2")
            .WithBody(ctx =>
            {
                TestAssert.FlagIsDisabled(ctx, "checkout-v2");
                Console.WriteLine("    -> Legacy checkout flow is active.");
                return Task.CompletedTask;
            })
            .Build())
    .AddScenario(
        TestScenarioBuilder.Create()
            .WithName("Payment Gateway - Variant")
            .WithDescription("Verifies the Stripe variant is selected when the payment-gateway flag routes to it.")
            .WhenFlagVariant("payment-gateway", "stripe")
            .WithBody(ctx =>
            {
                TestAssert.FlagIsEnabled(ctx, "payment-gateway");
                var variant = ctx.GetVariant("payment-gateway");
                TestAssert.AreEqual("stripe", variant ?? string.Empty);
                Console.WriteLine($"    -> Payment gateway variant '{variant}' is active.");
                return Task.CompletedTask;
            })
            .Build())
    .Build();

// 2. Create an in-memory provider pre-loaded with the expected flag states.
//    This replaces an external Unleash instance so the sample runs standalone.
var provider = new InMemoryFeatureFlagProvider(new Dictionary<string, FeatureFlagState>(StringComparer.OrdinalIgnoreCase)
{
    ["checkout-v2"]    = FeatureFlagState.Enabled("checkout-v2"),
    ["payment-gateway"] = FeatureFlagState.Enabled("payment-gateway", "stripe")
});

// 3. Wire up reporters.
var consoleReporter = new ConsoleTestReporter();

// 4. Create the event bus.
var eventBus = new TestEventBus();

// 5. Create the runner using the sequential strategy.
var runner = new DefaultTestRunner(
    eventBus,
    provider,
    new SequentialExecutionStrategy(),
    [consoleReporter]);

// 6. Run the suite.
Console.WriteLine("\nRunning suite...\n");
var result = await runner.RunAsync(suite);

// 7. Print final summary.
Console.WriteLine($"Final result: {(result.IsSuccess ? "ALL PASSED" : "SOME FAILED")}");
Console.WriteLine($"  Passed={result.PassedCount} Failed={result.FailedCount} Skipped={result.SkippedCount}");

return result.IsSuccess ? 0 : 1;


// ── InMemoryFeatureFlagProvider ────────────────────────────────────────────

/// <summary>
/// Simple in-memory implementation of IFeatureFlagProvider for testing and samples.
/// Not for production use — state is held in a dictionary and all overrides are local.
/// </summary>
sealed file class InMemoryFeatureFlagProvider : IFeatureFlagProvider
{
    private readonly Dictionary<string, FeatureFlagState> _states;
    private readonly HashSet<string> _overridden = new(StringComparer.OrdinalIgnoreCase);

    public string ProviderId => "in-memory";

    public InMemoryFeatureFlagProvider(Dictionary<string, FeatureFlagState> initialStates)
    {
        _states = new Dictionary<string, FeatureFlagState>(initialStates, StringComparer.OrdinalIgnoreCase);
    }

    public Task OverrideFlagAsync(FeatureFlagState state, CancellationToken ct = default)
    {
        _states[state.FlagKey] = state;
        _overridden.Add(state.FlagKey);
        return Task.CompletedTask;
    }

    public Task RemoveOverrideAsync(string flagKey, CancellationToken ct = default)
    {
        _overridden.Remove(flagKey);
        return Task.CompletedTask;
    }

    public Task RemoveAllOverridesAsync(CancellationToken ct = default)
    {
        _overridden.Clear();
        return Task.CompletedTask;
    }

    public Task<FeatureFlagState> GetFlagStateAsync(string flagKey, string? userId = null, CancellationToken ct = default)
    {
        var state = _states.TryGetValue(flagKey, out var s)
            ? s
            : FeatureFlagState.Disabled(flagKey);
        return Task.FromResult(state);
    }

    public Task<IReadOnlyList<string>> ListFlagKeysAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(_states.Keys.ToList().AsReadOnly());

    public Task<bool> IsHealthyAsync(CancellationToken ct = default) =>
        Task.FromResult(true);
}
