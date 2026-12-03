using FeatureFlag.Testing.Core.Commands;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Composite;

/// <summary>
/// Composite leaf — a single scenario backed by a user-supplied async delegate.
/// <para>
/// Execution: merges the scenario's pinned flags over the incoming context, applies every
/// effective flag to the context's provider (if any) as undoable commands, runs the body,
/// then restores the provider — also when the body fails or throws.
/// </para>
/// </summary>
public sealed class TestScenario : ITestComponent
{
    private readonly Func<TestContext, Task> _testBody;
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
        _testBody = testBody ?? throw new ArgumentNullException(nameof(testBody));
    }

    public void AddPrecondition(Func<TestContext, bool> condition) => _preconditions.Add(condition);

    public bool ShouldExecute(TestContext context) =>
        _preconditions.All(p => p(context.WithFlags(Id, RequiredFlagStates)));

    public async Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();

        var ctx = context.WithFlags(Id, RequiredFlagStates);
        var effectiveFlags = ctx.FlagStates.Values.ToList();

        if (!_preconditions.All(p => p(ctx)))
            return [TestResult.Skip(Id, Name, effectiveFlags, "Precondition not met")];

        var invoker = new TestCommandInvoker();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        TestResult result;

        try
        {
            if (ctx.FlagProvider is { } provider)
            {
                foreach (var state in effectiveFlags)
                    await invoker.ExecuteAsync(new FlagOverrideCommand(provider, state), ctx);
            }

            await _testBody(ctx);
            result = TestResult.Pass(Id, Name, sw.Elapsed, effectiveFlags, ctx.Logs);
        }
        catch (TestAssertionException ex)
        {
            result = TestResult.Fail(Id, Name, sw.Elapsed, effectiveFlags, ctx.Logs, ex.Message, ex);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            result = TestResult.Error(Id, Name, sw.Elapsed, effectiveFlags, ctx.Logs, ex);
        }
        finally
        {
            sw.Stop();
        }

        try
        {
            await invoker.UndoAllAsync(ctx);
        }
        catch (AggregateException ex)
        {
            // A scenario that leaves flags overridden poisons every scenario after it,
            // so failed cleanup is reported as an error even if the body passed.
            var message = $"Flag cleanup failed: {string.Join("; ", ex.InnerExceptions.Select(e => e.Message))}";
            result = TestResult.Error(Id, Name, sw.Elapsed, effectiveFlags, ctx.Logs, ex, message);
        }

        return [result];
    }
}
