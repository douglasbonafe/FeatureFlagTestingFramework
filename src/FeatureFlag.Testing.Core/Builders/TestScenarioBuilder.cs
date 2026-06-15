using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Builders;

/// <summary>
/// Builder pattern (GoF) — fluent API for constructing TestScenario instances.
/// Keeps the scenario class clean and validates configuration before build.
/// </summary>
public sealed class TestScenarioBuilder
{
    private string? _id;
    private string? _name;
    private string? _description;
    private Func<TestContext, Task>? _body;
    private readonly List<FeatureFlagState> _flagStates = [];
    private readonly List<string> _tags = [];
    private readonly List<Func<TestContext, bool>> _preconditions = [];

    public static TestScenarioBuilder Create() => new();

    public TestScenarioBuilder WithId(string id) { _id = id; return this; }
    public TestScenarioBuilder WithName(string name) { _name = name; return this; }
    public TestScenarioBuilder WithDescription(string description) { _description = description; return this; }
    public TestScenarioBuilder WithTag(string tag) { _tags.Add(tag); return this; }

    public TestScenarioBuilder WithBody(Func<TestContext, Task> body) { _body = body; return this; }
    public TestScenarioBuilder WithBody(Action<TestContext> body)
    {
        _body = ctx => { body(ctx); return Task.CompletedTask; };
        return this;
    }

    public TestScenarioBuilder WhenFlagEnabled(string flagKey)
    {
        _flagStates.Add(FeatureFlagState.Enabled(flagKey));
        return this;
    }

    public TestScenarioBuilder WhenFlagDisabled(string flagKey)
    {
        _flagStates.Add(FeatureFlagState.Disabled(flagKey));
        return this;
    }

    public TestScenarioBuilder WhenFlagVariant(string flagKey, string variant)
    {
        _flagStates.Add(FeatureFlagState.Enabled(flagKey, variant));
        return this;
    }

    public TestScenarioBuilder WithPrecondition(Func<TestContext, bool> condition)
    {
        _preconditions.Add(condition);
        return this;
    }

    public TestScenario Build()
    {
        if (string.IsNullOrWhiteSpace(_name))
            throw new InvalidOperationException("Scenario name is required.");

        if (_body is null)
            throw new InvalidOperationException("Scenario body is required.");

        var id = _id ?? Guid.NewGuid().ToString("N")[..8];

        var scenario = new TestScenario(id, _name!, _body, _flagStates, _description, _tags);

        foreach (var precondition in _preconditions)
            scenario.AddPrecondition(precondition);

        return scenario;
    }
}
