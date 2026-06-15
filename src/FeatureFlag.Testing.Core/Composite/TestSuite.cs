using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Composite;

/// <summary>
/// Composite node — groups test scenarios and nested suites.
/// Collects all child results into a flat stream.
/// </summary>
public sealed class TestSuite : ITestComponent
{
    private readonly List<ITestComponent> _children = [];

    public string Id { get; }
    public string Name { get; }
    public string? Description { get; }
    public IReadOnlyList<FeatureFlagState> RequiredFlagStates { get; }
    public IReadOnlyList<ITestComponent> Children => _children.AsReadOnly();

    public TestSuite(string id, string name, string? description = null)
    {
        Id = id;
        Name = name;
        Description = description;
        RequiredFlagStates = Array.Empty<FeatureFlagState>();
    }

    public void Add(ITestComponent component) => _children.Add(component);

    public void Remove(ITestComponent component) => _children.Remove(component);

    public bool ShouldExecute(TestContext context) => true;

    public async Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context)
    {
        var results = new List<TestResult>();

        foreach (var child in _children)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            var childResults = await child.ExecuteAsync(context);
            results.AddRange(childResults);
        }

        return results;
    }
}
