namespace FeatureFlag.Testing.Core.Models;

public enum TestStatus { Passed, Failed, Skipped, Error }

/// <summary>
/// Immutable result of a single test scenario execution.
/// </summary>
public sealed class TestResult
{
    public string ScenarioId { get; }
    public string ScenarioName { get; }
    public TestStatus Status { get; }
    public TimeSpan Duration { get; }
    public string? ErrorMessage { get; }
    public Exception? Exception { get; }
    public IReadOnlyList<FeatureFlagState> FlagStates { get; }
    public IReadOnlyList<string> Logs { get; }
    public DateTimeOffset ExecutedAt { get; }

    private TestResult(
        string scenarioId,
        string scenarioName,
        TestStatus status,
        TimeSpan duration,
        IEnumerable<FeatureFlagState> flagStates,
        IEnumerable<string> logs,
        string? errorMessage = null,
        Exception? exception = null)
    {
        ScenarioId = scenarioId;
        ScenarioName = scenarioName;
        Status = status;
        Duration = duration;
        FlagStates = flagStates.ToList().AsReadOnly();
        Logs = logs.ToList().AsReadOnly();
        ErrorMessage = errorMessage;
        Exception = exception;
        ExecutedAt = DateTimeOffset.UtcNow;
    }

    public static TestResult Pass(string id, string name, TimeSpan duration,
        IEnumerable<FeatureFlagState> flags, IEnumerable<string> logs) =>
        new(id, name, TestStatus.Passed, duration, flags, logs);

    public static TestResult Fail(string id, string name, TimeSpan duration,
        IEnumerable<FeatureFlagState> flags, IEnumerable<string> logs,
        string message, Exception? ex = null) =>
        new(id, name, TestStatus.Failed, duration, flags, logs, message, ex);

    public static TestResult Skip(string id, string name,
        IEnumerable<FeatureFlagState> flags, string reason) =>
        new(id, name, TestStatus.Skipped, TimeSpan.Zero, flags, [], reason);

    public static TestResult Error(string id, string name, TimeSpan duration,
        IEnumerable<FeatureFlagState> flags, IEnumerable<string> logs, Exception ex) =>
        new(id, name, TestStatus.Error, duration, flags, logs, ex.Message, ex);

    public bool IsSuccess => Status == TestStatus.Passed;
}
