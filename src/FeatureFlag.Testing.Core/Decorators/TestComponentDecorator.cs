using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Decorators;

/// <summary>
/// Decorator base (GoF) — wraps any ITestComponent to add cross-cutting behaviour
/// without changing the wrapped component's class.
/// </summary>
public abstract class TestComponentDecorator : ITestComponent
{
    protected readonly ITestComponent Inner;

    protected TestComponentDecorator(ITestComponent inner)
    {
        Inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public virtual string Id => Inner.Id;
    public virtual string Name => Inner.Name;
    public virtual string? Description => Inner.Description;
    public virtual IReadOnlyList<FeatureFlagState> RequiredFlagStates => Inner.RequiredFlagStates;

    public virtual bool ShouldExecute(TestContext context) => Inner.ShouldExecute(context);

    public abstract Task<IEnumerable<TestResult>> ExecuteAsync(TestContext context);
}
