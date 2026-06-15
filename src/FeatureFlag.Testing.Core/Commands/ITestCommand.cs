using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Commands;

/// <summary>
/// Command pattern (GoF) — encapsulates a test action as an object,
/// enabling undo, queuing and logging of test operations.
/// </summary>
public interface ITestCommand
{
    string CommandName { get; }
    Task ExecuteAsync(TestContext context);
    Task UndoAsync(TestContext context);
}
