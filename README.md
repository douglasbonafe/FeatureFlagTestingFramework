# Feature Flag Testing Framework

[![CI](https://github.com/your-org/feature-flag-testing-framework/actions/workflows/ci.yml/badge.svg)](https://github.com/your-org/feature-flag-testing-framework/actions/workflows/ci.yml)

A composable, provider-agnostic .NET 8 framework for writing integration tests that depend on feature flags. Built on SOLID principles and Gang of Four design patterns.

---

## Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                    FeatureFlag.Testing.Core                      │
│                                                                   │
│  Interfaces          Models              Patterns                 │
│  ─────────────       ──────────          ──────────────────────  │
│  IFeatureFlagProvider  FeatureFlagState  Composite (TestSuite)   │
│  ITestReporter         TestResult        Builder (ScenarioBuilder)│
│  ITestRunner           TestSuiteResult   Template Method (Runner) │
│  ITestComponent        TestContext       Strategy (Execution)     │
│  ITestExecutionStrategy                  Observer (EventBus)      │
│  IFeatureFlagProviderFactory             Decorator (Retry/Log)    │
│                                          Chain of Resp (Validators)│
│                                          Command (TestCommand)     │
└────────────────────────┬────────────────────────────────────────┘
                         │ references
          ┌──────────────┼──────────────┐
          │              │              │
          ▼              ▼              ▼
  ┌───────────────┐ ┌──────────┐ ┌─────────────┐
  │ .Unleash      │ │ .Runner  │ │ .Reporting  │
  │               │ │          │ │             │
  │ Unleash Admin │ │ Default  │ │ Console     │
  │ API via HTTP  │ │ Runner   │ │ JSON Lines  │
  │ Provider +    │ │ Orchestr.│ │ HTML Report │
  │ Factory       │ │          │ │             │
  └───────────────┘ └──────────┘ └─────────────┘
          │              │              │
          └──────────────┼──────────────┘
                         ▼
                 ┌───────────────┐
                 │    Sample /   │
                 │    Tests      │
                 └───────────────┘
```

---

## Quick Start

```csharp
// 1. Build a suite with the fluent builder API
var suite = new TestSuiteBuilder()
    .WithName("Checkout Suite")
    .AddScenario(
        TestScenarioBuilder.Create()
            .WithName("New checkout when flag ON")
            .WhenFlagEnabled("checkout-v2")
            .WithBody(ctx =>
            {
                TestAssert.FlagIsEnabled(ctx, "checkout-v2");
                return Task.CompletedTask;
            })
            .Build())
    .AddScenario(
        TestScenarioBuilder.Create()
            .WithName("Legacy checkout when flag OFF")
            .WhenFlagDisabled("checkout-v2")
            .WithBody(ctx =>
            {
                TestAssert.FlagIsDisabled(ctx, "checkout-v2");
                return Task.CompletedTask;
            })
            .Build())
    .Build();

// 2. Wire up dependencies
var services = new ServiceCollection()
    .AddLogging()
    .AddUnleashFeatureFlagProvider(cfg =>
    {
        cfg.ApiUrl      = "https://unleash.example.com";
        cfg.ApiToken    = Environment.GetEnvironmentVariable("UNLEASH_TOKEN")!;
        cfg.Environment = "test";
    })
    .BuildServiceProvider();

var provider  = services.GetRequiredService<IFeatureFlagProviderFactory>().Create();
var eventBus  = new TestEventBus();
var reporter  = new ConsoleTestReporter();
var runner    = new DefaultTestRunner(eventBus, provider, new SequentialExecutionStrategy(), [reporter]);

// 3. Run
var result = await runner.RunAsync(suite);
Console.WriteLine(result.IsSuccess ? "All passed!" : $"{result.FailedCount} scenario(s) failed.");
```

---

## GoF Patterns

| Pattern | Where |
|---|---|
| **Composite** | `TestSuite` / `TestScenario` implement `ITestComponent` — suites nest recursively |
| **Builder** | `TestScenarioBuilder`, `TestSuiteBuilder` — fluent, validated construction |
| **Template Method** | `AbstractTestRunner` — skeleton run loop; subclasses fill hook methods |
| **Strategy** | `ITestExecutionStrategy` — swap Sequential / Parallel / FlagMatrix at runtime |
| **Observer** | `TestEventBus` — pub/sub lifecycle events to multiple `ITestEventObserver`s |
| **Decorator** | `RetryTestComponentDecorator`, `LoggingTestComponentDecorator` — wrap any `ITestComponent` |
| **Abstract Factory** | `IFeatureFlagProviderFactory` / `UnleashProviderFactory` — provider creation without tight coupling |
| **Chain of Responsibility** | `ITestValidationHandler` chain — composable pre-run validators |
| **Command** | `ITestCommand` / `TestCommandInvoker` — encapsulate test actions with undo support |
| **Façade** | `FeatureFlagTestOrchestrator` — single entry point for override → run → cleanup |

---

## Unleash Integration Setup

1. Install the Unleash package reference in your project (already included in `FeatureFlag.Testing.Unleash`).
2. Register the provider via the extension method:

```csharp
services.AddUnleashFeatureFlagProvider(cfg =>
{
    cfg.ApiUrl      = "https://unleash.mycompany.com";
    cfg.ApiToken    = "*:test.your-api-token";
    cfg.Environment = "test";
    cfg.AppName     = "my-integration-tests";
    cfg.HttpTimeout = TimeSpan.FromSeconds(15);
});
```

3. Resolve `IFeatureFlagProviderFactory` and call `.Create()` to get a provider instance, or let the DI container resolve it through `FeatureFlagProviderRegistry`.

The provider calls:
- `POST /api/admin/features/{key}/environments/{env}/on|off` to override flags
- `GET  /api/admin/features/{key}` to read flag state
- `GET  /api/admin/features` to list all flag keys
- `GET  /api/admin/health` for health checks

---

## Running Tests

```bash
# Run all unit tests
dotnet test tests/FeatureFlag.Testing.Core.Tests

# Run the self-contained sample (no Unleash needed)
dotnet run --project samples/FeatureFlag.Testing.Sample

# Build everything
dotnet build FeatureFlagTestingFramework.sln

# Full CI pass
dotnet test FeatureFlagTestingFramework.sln --configuration Release
```

---

## Project Structure

```
FeatureFlagTestingFramework/
├── src/
│   ├── FeatureFlag.Testing.Core/        # Interfaces, models, GoF abstractions
│   ├── FeatureFlag.Testing.Unleash/     # Unleash Admin API provider
│   ├── FeatureFlag.Testing.Runner/      # DefaultTestRunner + Orchestrator
│   └── FeatureFlag.Testing.Reporting/   # Console, JSON, HTML reporters
├── tests/
│   └── FeatureFlag.Testing.Core.Tests/  # xUnit unit tests
├── samples/
│   └── FeatureFlag.Testing.Sample/      # Runnable demo
├── .github/workflows/ci.yml
├── Directory.Build.props
└── FeatureFlagTestingFramework.sln
```
