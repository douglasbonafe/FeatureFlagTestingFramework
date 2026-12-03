using FeatureFlag.Testing.Core.Composite;

namespace FeatureFlag.Testing.Core.Builders;

/// <summary>
/// Fluent builder for <see cref="TestSuite"/> composites.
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

    public TestSuiteBuilder Add(ITestComponent component)
    {
        _components.Add(component ?? throw new ArgumentNullException(nameof(component)));
        return this;
    }

    public TestSuiteBuilder AddScenario(Action<TestScenarioBuilder> configure)
    {
        var builder = TestScenarioBuilder.Create();
        configure(builder);
        return Add(builder.Build());
    }

    public TestSuiteBuilder AddSuite(Action<TestSuiteBuilder> configure)
    {
        var builder = Create();
        configure(builder);
        return Add(builder.Build());
    }

    public TestSuite Build()
    {
        if (string.IsNullOrWhiteSpace(_name))
            throw new InvalidOperationException("Suite name is required.");

        var ids = _components.GroupBy(c => c.Id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (ids.Count > 0)
            throw new InvalidOperationException($"Duplicate component id(s) in suite '{_name}': {string.Join(", ", ids)}");

        var suite = new TestSuite(_id ?? _name.ToLowerInvariant().Replace(' ', '-'), _name, _description);
        foreach (var component in _components)
            suite.Add(component);

        return suite;
    }
}
