using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Commands;

/// <summary>
/// Invoker in Command pattern — maintains an ordered command history
/// and supports rollback of all executed commands.
/// </summary>
public sealed class TestCommandInvoker
{
    private readonly Stack<ITestCommand> _history = new();

    public async Task ExecuteAsync(ITestCommand command, TestContext context)
    {
        ArgumentNullException.ThrowIfNull(command);
        await command.ExecuteAsync(context);
        _history.Push(command);
    }

    public async Task UndoLastAsync(TestContext context)
    {
        if (_history.TryPop(out var command))
            await command.UndoAsync(context);
    }

    public async Task UndoAllAsync(TestContext context)
    {
        while (_history.TryPop(out var command))
            await command.UndoAsync(context);
    }

    public int HistoryCount => _history.Count;
}
