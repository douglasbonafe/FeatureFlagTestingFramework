using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Commands;

/// <summary>
/// Command that forces one flag into a state on a provider; undo restores the original.
/// </summary>
public sealed class FlagOverrideCommand : ITestCommand
{
    private readonly IFeatureFlagProvider _provider;

    public FeatureFlagState State { get; }

    public FlagOverrideCommand(IFeatureFlagProvider provider, FeatureFlagState state)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        State = state ?? throw new ArgumentNullException(nameof(state));
    }

    public string CommandName => $"override {State}";

    public Task ExecuteAsync(TestContext context) =>
        _provider.OverrideFlagAsync(State, context.CancellationToken);

    // Cleanup must run even when the scenario was cancelled.
    public Task UndoAsync(TestContext context) =>
        _provider.RemoveOverrideAsync(State.FlagKey, CancellationToken.None);
}
