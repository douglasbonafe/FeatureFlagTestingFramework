using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Composite;

/// <summary>
/// Composite node — groups scenarios and nested suites and concatenates their results in order.
/// </summary>
public sealed class TestSuite : ITestComponent
{
    private readonly List<ITestComponent> _children = [];

    public string Id { get; }
    public string Name { get; }
    public string? Description { get; }
    public IReadOnlyList<FeatureFlagState> RequiredFlagStates { get; } = [];
    public IReadOnlyList<ITestComponent> Children => _children.AsReadOnly();

    public TestSuite(string id, string name, string? description = null)
    {
        Id = id;
        Name = name;
        Description = description;
    }

    public void Add(ITestComponent component) =>
        _children.Add(component ?? throw new ArgumentNullException(nameof(component)));

    public bool Remove(ITestComponent component) => _children.Remove(component);

    public bool ShouldExecute(TestContext context) => true;

    public async Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context)
    {
        var results = new List<TestResult>();

        foreach (var child in _children)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            results.AddRange(await child.ExecuteAsync(context));
        }

        return results;
    }
}
