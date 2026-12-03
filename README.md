# Feature Flag Testing Framework

[![CI](https://github.com/douglasbonafe/FeatureFlagTestingFramework/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/douglasbonafe/FeatureFlagTestingFramework/actions/workflows/ci.yml)

> **Demo project, demo pipeline.** This repository is a portfolio demo, so its CI is a demo too. To save GitHub Actions minutes it does not run on every push or pull request: it runs on a schedule, on the 1st and 16th of each month (about every 15 days), and on demand from the Actions tab. To use it as a real gate, add `push` and `pull_request` triggers back to the workflow. GitHub pauses scheduled workflows after 60 days without repository activity; re-enable them from the Actions tab.

A small .NET 8 library for testing code paths that depend on feature flags. A scenario declares
the flag states it needs ("checkout-v2 on", "payment-routing on with variant adyen"); the runner
applies those overrides through a flag provider, runs the test body, and restores every flag to
its original value afterwards, even when the body fails or the override itself fails part-way.

The problem it addresses: flag-dependent tests usually toggle flags by hand and forget to switch
them back, so one test's flags leak into the next, and the "off" path is rarely tested at all.

## Demo: an online store's checkout

`samples/FeatureFlag.Testing.Sample` contains a `CheckoutService` whose pricing depends on two flags:

| Flag | Behaviour |
|---|---|
| `checkout-v2` | on: free shipping from 50.00, otherwise 4.99. Off (legacy): flat 5.99 |
| `payment-routing` | on with variant `adyen`: route payments to Adyen; anything else: Stripe |

The demo runs two suites against it with an in-memory flag provider, so it needs no external service:

- **Checkout pricing**: 5 scenarios, including the 50.00 boundary and one cent below it.
- **Checkout invariants**: 2 scenarios run under every combination of both flags (4 rows, 8 results)
  through the flag-matrix strategy.

```bash
dotnet run --project samples/FeatureFlag.Testing.Sample
```

It prints the results, writes `artifacts/results.jsonl` and `artifacts/report.html`, checks that no
override was left behind, and exits non-zero if any scenario failed or a flag was not restored.

## Writing a suite

```csharp
var provider = new InMemoryFeatureFlagProvider([FeatureFlagState.Enabled("checkout-v2")]);
var checkout = new CheckoutService(provider);

var suite = TestSuiteBuilder.Create()
    .WithName("Checkout pricing")
    .AddScenario(s => s
        .WithName("legacy: flat 5.99 shipping")
        .WhenFlagDisabled("checkout-v2")
        .WithBody(async ctx =>
        {
            var quote = await checkout.QuoteAsync([new CartLine("JKT-007", 120.00m, 1)], ctx.CancellationToken);
            TestAssert.AreEqual(5.99m, quote.Shipping);
        }))
    .Build();

var result = await new DefaultTestRunner(new TestEventBus(), provider, new SequentialExecutionStrategy(),
        [new ConsoleTestReporter()])
    .RunAsync(suite);
```

Before running, the runner validates that the provider is healthy and that every flag the suite
pins exists in the provider (a typo such as `chekout-v2` fails the run instead of silently testing
nothing). A failed `TestAssert` gives a `Failed` result; any other exception gives `Error`; a
scenario whose precondition is false is `Skipped` without touching the provider.

## Projects

| Project | Contents |
|---|---|
| `FeatureFlag.Testing.Core` | Scenario/suite model, builders, runner template, execution strategies (sequential, flag matrix), retry and logging decorators, pre-run validators, flag-override commands with undo, event bus, in-memory provider |
| `FeatureFlag.Testing.Runner` | `DefaultTestRunner`: validation chain plus reporters (a reporter that throws is logged, not fatal) |
| `FeatureFlag.Testing.Reporting` | Console, JSON Lines and self-contained HTML reporters |
| `FeatureFlag.Testing.Unleash` | Provider for the Unleash Admin API |
| `tests/FeatureFlag.Testing.Tests` | xUnit tests, including an end-to-end run of the sample suites |

## Unleash provider

```csharp
var services = new ServiceCollection()
    .AddUnleashFeatureFlagProvider(cfg =>
    {
        cfg.ApiUrl = "https://unleash.example.com";
        cfg.ApiToken = Environment.GetEnvironmentVariable("UNLEASH_ADMIN_TOKEN")!;
        cfg.Project = "default";
        cfg.Environment = "development";
    })
    .BuildServiceProvider();

var provider = services.GetRequiredService<FeatureFlagProviderRegistry>().Create("unleash");
```

It uses these Admin API endpoints: `GET /api/admin/projects/{project}/features/{flag}`,
`POST /api/admin/projects/{project}/features/{flag}/environments/{env}/on|off`,
`GET /api/admin/projects/{project}/features` and `GET /health`. An override records the flag's
original enabled state in the configured environment and puts it back on restore.

Limits, stated plainly:

- It has been tested only against an in-process fake of those endpoints (`FakeUnleashServer` in the
  tests), not against a running Unleash instance.
- It toggles enabled/disabled only. Variant overrides throw `NotSupportedException`; use the
  in-memory provider for variant scenarios.
- It changes shared server state. Point it at a dedicated test environment, not at production.

## Design notes

- The GoF patterns here are the ones the runtime path actually uses: Composite (suites and scenarios),
  Builder, Template Method (`AbstractTestRunner`), Strategy (sequential vs flag matrix), Decorator
  (retry, logging), Chain of Responsibility (pre-run validation), Command (flag override with undo),
  Observer (event bus) and a factory registry for providers.
- There is no parallel execution strategy: scenarios share one flag provider, so running them
  concurrently would let one scenario's overrides leak into another.
- Cleanup undoes overrides in reverse order and attempts every undo even if one fails; a cleanup
  failure turns the scenario result into `Error` so it cannot pass silently.

## Build and test

Requires the .NET 8 SDK.

```bash
dotnet restore --locked-mode
dotnet build -c Release
dotnet test
```

Dependencies are pinned with NuGet lock files (`packages.lock.json`); warnings are treated as errors
and NuGet vulnerability audit is on.

## CI

`.github/workflows/ci.yml` runs on the 1st and 16th of each month and on demand: locked restore, Release
build, tests, then the sample demo. Test results (`.trx`) and the sample's reports are uploaded as a
build artifact. No secrets are needed.
