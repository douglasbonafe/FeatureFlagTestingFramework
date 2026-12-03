using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Commands;

/// <summary>
/// Invoker in the Command pattern — records executed commands and undoes them in
/// reverse order (LIFO), so nested state changes unwind correctly.
/// </summary>
public sealed class TestCommandInvoker
{
    private readonly Stack<ITestCommand> _history = new();

    public int HistoryCount => _history.Count;

    /// <summary>Executes the command; it is recorded only if it succeeded.</summary>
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

    /// <summary>
    /// Undoes every recorded command, newest first. Every undo is attempted even if an
    /// earlier one throws; failures are rethrown together as an <see cref="AggregateException"/>.
    /// </summary>
    public async Task UndoAllAsync(TestContext context)
    {
        List<Exception>? errors = null;

        while (_history.TryPop(out var command))
        {
            try
            {
                await command.UndoAsync(context);
            }
            catch (Exception ex)
            {
                (errors ??= []).Add(new InvalidOperationException($"Undo of '{command.CommandName}' failed: {ex.Message}", ex));
            }
        }

        if (errors is not null)
            throw new AggregateException(errors);
    }
}
