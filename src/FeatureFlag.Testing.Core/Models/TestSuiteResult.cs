namespace FeatureFlag.Testing.Core.Models;

/// <summary>
/// Aggregated result of a suite run.
/// </summary>
public sealed class TestSuiteResult
{
    public string SuiteName { get; }
    public IReadOnlyList<TestResult> Results { get; }
    public TimeSpan TotalDuration { get; }
    public DateTimeOffset StartedAt { get; }
    public DateTimeOffset CompletedAt { get; }

    public int TotalCount => Results.Count;
    public int PassedCount => Results.Count(r => r.Status == TestStatus.Passed);
    public int FailedCount => Results.Count(r => r.Status == TestStatus.Failed);
    public int SkippedCount => Results.Count(r => r.Status == TestStatus.Skipped);
    public int ErrorCount => Results.Count(r => r.Status == TestStatus.Error);

    /// <summary>True when nothing failed or errored. Skipped scenarios do not fail a suite.</summary>
    public bool IsSuccess => FailedCount == 0 && ErrorCount == 0;

    /// <summary>Passed / executed (skipped scenarios excluded), as a percentage. 0 when nothing executed.</summary>
    public double PassRate
    {
        get
        {
            var executed = TotalCount - SkippedCount;
            return executed == 0 ? 0 : (double)PassedCount / executed * 100;
        }
    }

    public TestSuiteResult(
        string suiteName,
        IEnumerable<TestResult> results,
        DateTimeOffset startedAt,
        DateTimeOffset completedAt)
    {
        SuiteName = suiteName;
        Results = results.ToList().AsReadOnly();
        StartedAt = startedAt;
        CompletedAt = completedAt;
        TotalDuration = completedAt - startedAt;
    }

    public IEnumerable<TestResult> GetFailed() =>
        Results.Where(r => r.Status is TestStatus.Failed or TestStatus.Error);
}
