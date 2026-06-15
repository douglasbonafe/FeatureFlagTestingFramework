using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Composite;

/// <summary>
/// Composite leaf — a single test scenario backed by a user-supplied async delegate.
/// </summary>
public sealed class TestScenario : ITestComponent
{
    private readonly Func<TestContext, Task> _testBody;
    private readonly List<string> _logs = [];
    private readonly List<Func<TestContext, bool>> _preconditions = [];

    public string Id { get; }
    public string Name { get; }
    public string? Description { get; }
    public IReadOnlyList<FeatureFlagState> RequiredFlagStates { get; }
    public IReadOnlyList<string> Tags { get; }

    public TestScenario(
        string id,
        string name,
        Func<TestContext, Task> testBody,
        IEnumerable<FeatureFlagState> requiredFlagStates,
        string? description = null,
        IEnumerable<string>? tags = null)
    {
        Id = id;
        Name = name;
        Description = description;
        RequiredFlagStates = requiredFlagStates.ToList().AsReadOnly();
        Tags = (tags ?? []).ToList().AsReadOnly();
        _testBody = testBody;
    }

    public void AddPrecondition(Func<TestContext, bool> condition) =>
        _preconditions.Add(condition);

    public bool ShouldExecute(TestContext context) =>
        _preconditions.All(p => p(context));

    public async Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context)
    {
        if (!ShouldExecute(context))
            return [TestResult.Skip(Id, Name, RequiredFlagStates, "Precondition not met")];

        _logs.Clear();
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            await _testBody(context);
            sw.Stop();
            return [TestResult.Pass(Id, Name, sw.Elapsed, RequiredFlagStates, _logs)];
        }
        catch (TestAssertionException ex)
        {
            sw.Stop();
            return [TestResult.Fail(Id, Name, sw.Elapsed, RequiredFlagStates, _logs, ex.Message, ex)];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            sw.Stop();
            return [TestResult.Error(Id, Name, sw.Elapsed, RequiredFlagStates, _logs, ex)];
        }
    }

    internal void Log(string message) => _logs.Add($"[{DateTimeOffset.UtcNow:HH:mm:ss.fff}] {message}");
}
