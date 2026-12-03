using FeatureFlag.Testing.Core.Commands;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Core.Providers;
using static FeatureFlag.Testing.Tests.Flags;

namespace FeatureFlag.Testing.Tests;

public sealed class CommandAndProviderTests
{
    private static readonly TestContext Ctx = new("ctx", []);

    private sealed class LoggingCommand(string name, List<string> log, bool failUndo = false) : ITestCommand
    {
        public string CommandName => name;
        public Task ExecuteAsync(TestContext context) { log.Add($"do {name}"); return Task.CompletedTask; }
        public Task UndoAsync(TestContext context)
        {
            log.Add($"undo {name}");
            return failUndo ? throw new IOException($"{name} undo broke") : Task.CompletedTask;
        }
    }

    [Fact]
    public async Task UndoAll_runs_in_reverse_order_and_keeps_going_after_a_failure()
    {
        var log = new List<string>();
        var invoker = new TestCommandInvoker();
        await invoker.ExecuteAsync(new LoggingCommand("1", log), Ctx);
        await invoker.ExecuteAsync(new LoggingCommand("2", log, failUndo: true), Ctx);
        await invoker.ExecuteAsync(new LoggingCommand("3", log), Ctx);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => invoker.UndoAllAsync(Ctx));

        Assert.Equal(["do 1", "do 2", "do 3", "undo 3", "undo 2", "undo 1"], log);
        Assert.Contains("2 undo broke", Assert.Single(ex.InnerExceptions).Message);
        Assert.Equal(0, invoker.HistoryCount);
    }

    private sealed class BrokenCommand : ITestCommand
    {
        public string CommandName => "broken";
        public Task ExecuteAsync(TestContext context) => throw new IOException("flag service down");
        public Task UndoAsync(TestContext context) => throw new InvalidOperationException("must not be undone");
    }

    [Fact]
    public async Task A_command_that_fails_to_execute_is_not_recorded_for_undo()
    {
        var invoker = new TestCommandInvoker();
        await invoker.ExecuteAsync(new FlagOverrideCommand(new InMemoryFeatureFlagProvider([]), On("x")), Ctx);

        await Assert.ThrowsAsync<IOException>(() => invoker.ExecuteAsync(new BrokenCommand(), Ctx));

        Assert.Equal(1, invoker.HistoryCount);
        await invoker.UndoAllAsync(Ctx); // would throw if the broken command had been recorded
    }

    [Fact]
    public async Task InMemory_restore_returns_the_original_state_even_after_several_overrides()
    {
        var provider = new InMemoryFeatureFlagProvider([On("payment-routing", "stripe")]);

        await provider.OverrideFlagAsync(Off("payment-routing"));
        await provider.OverrideFlagAsync(On("payment-routing", "adyen"));
        Assert.Equal("adyen", (await provider.GetFlagStateAsync("payment-routing")).Variant);

        await provider.RemoveOverrideAsync("PAYMENT-ROUTING");

        Assert.Equal(On("payment-routing", "stripe"), await provider.GetFlagStateAsync("payment-routing"));
        Assert.Empty(provider.OverriddenKeys);
    }

    [Fact]
    public async Task InMemory_restore_removes_a_flag_that_did_not_exist_before()
    {
        var provider = new InMemoryFeatureFlagProvider([On("a")]);
        await provider.OverrideFlagAsync(On("brand-new"));
        Assert.Contains("brand-new", await provider.ListFlagKeysAsync());

        await provider.RemoveAllOverridesAsync();

        Assert.Equal(["a"], await provider.ListFlagKeysAsync());
        Assert.False((await provider.GetFlagStateAsync("brand-new")).IsEnabled);
    }

    [Fact]
    public async Task Removing_an_override_that_was_never_set_changes_nothing()
    {
        var provider = new InMemoryFeatureFlagProvider([On("a")]);
        await provider.RemoveOverrideAsync("a");
        Assert.True((await provider.GetFlagStateAsync("a")).IsEnabled);
    }
}
