using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Builders;

/// <summary>
/// Builder for constructing TestSuite composites with a fluent API.
/// </summary>
public sealed class TestSuiteBuilder
{
    private string? _id;
    private string? _name;
    private string? _description;
    private readonly List<ITestComponent> _components = [];

    public static TestSuiteBuilder Create() => new();

    public TestSuiteBuilder WithId(string id) { _id = id; return this; }
    public TestSuiteBuilder WithName(string name) { _name = name; return this; }
    public TestSuiteBuilder WithDescription(string description) { _description = description; return this; }

    public TestSuiteBuilder AddScenario(TestScenario scenario)
    {
        _components.Add(scenario);
        return this;
    }

    public TestSuiteBuilder AddScenario(Action<TestScenarioBuilder> configure)
    {
        var builder = TestScenarioBuilder.Create();
        configure(builder);
        _components.Add(builder.Build());
        return this;
    }

    public TestSuiteBuilder AddSuite(TestSuite suite)
    {
        _components.Add(suite);
        return this;
    }

    public TestSuiteBuilder AddSuite(Action<TestSuiteBuilder> configure)
    {
        var builder = Create();
        configure(builder);
        _components.Add(builder.Build());
        return this;
    }

    public TestSuite Build()
    {
        if (string.IsNullOrWhiteSpace(_name))
            throw new InvalidOperationException("Suite name is required.");

        var id = _id ?? Guid.NewGuid().ToString("N")[..8];
        var suite = new TestSuite(id, _name!, _description);

        foreach (var component in _components)
            suite.Add(component);

        return suite;
    }
}
