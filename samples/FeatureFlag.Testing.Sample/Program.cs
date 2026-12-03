using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Observers;
using FeatureFlag.Testing.Core.Strategies;
using FeatureFlag.Testing.Reporting;
using FeatureFlag.Testing.Runner;
using FeatureFlag.Testing.Sample;

// Demo: test an online store's checkout under different feature-flag states.
// No external services: flags live in an in-memory provider that the checkout reads from.
var artifacts = args.Length > 0 ? args[0] : "artifacts";
Directory.CreateDirectory(artifacts);

var provider = CheckoutSuites.CreateProvider();
var checkout = new CheckoutService(provider);

ITestReporter[] reporters =
[
    new ConsoleTestReporter(),
    new JsonTestReporter(Path.Combine(artifacts, "results.jsonl")),
    new HtmlTestReporter(Path.Combine(artifacts, "report.html")),
];

var pricing = await new DefaultTestRunner(new TestEventBus(), provider, new SequentialExecutionStrategy(), reporters)
    .RunAsync(CheckoutSuites.Pricing(checkout));

var invariants = await new DefaultTestRunner(new TestEventBus(), provider, CheckoutSuites.Matrix(), reporters)
    .RunAsync(CheckoutSuites.Invariants(checkout));

// The provider must be back to its original configuration after both runs.
var leaked = provider.OverriddenKeys;
var v2AfterRun = (await provider.GetFlagStateAsync(CheckoutService.CheckoutV2)).IsEnabled;
Console.WriteLine($"Overrides left after run: {(leaked.Count == 0 ? "none" : string.Join(", ", leaked))}; checkout-v2 restored to on: {v2AfterRun}");
Console.WriteLine($"Reports written to {Path.GetFullPath(artifacts)}");

var ok = pricing.IsSuccess && invariants.IsSuccess && leaked.Count == 0 && v2AfterRun;
return ok ? 0 : 1;
