using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Reporting;

/// <summary>
/// Plain-text summary: one line per scenario (status, name, duration, flags, error) and totals.
/// Writes to stdout by default; inject a <see cref="TextWriter"/> to capture output.
/// </summary>
public sealed class ConsoleTestReporter : ITestReporter
{
    private readonly TextWriter _out;

    public ConsoleTestReporter(TextWriter? output = null) => _out = output ?? Console.Out;

    public async Task ReportSuiteResultAsync(TestSuiteResult suite, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var separator = new string('-', 72);

        await _out.WriteLineAsync(separator);
        await _out.WriteLineAsync($"Suite: {suite.SuiteName}");
        await _out.WriteLineAsync(separator);

        foreach (var r in suite.Results)
            await _out.WriteLineAsync(FormatScenario(r));

        await _out.WriteLineAsync(separator);
        await _out.WriteLineAsync(
            $"Total: {suite.TotalCount}  Passed: {suite.PassedCount}  Failed: {suite.FailedCount}  " +
            $"Skipped: {suite.SkippedCount}  Errors: {suite.ErrorCount}  Pass rate: {suite.PassRate:F1}%");
        await _out.WriteLineAsync(suite.IsSuccess ? "SUITE PASSED" : "SUITE FAILED");
        await _out.WriteLineAsync(separator);
    }

    public static string FormatScenario(TestResult r)
    {
        var label = r.Status switch
        {
            TestStatus.Passed => "PASS ",
            TestStatus.Failed => "FAIL ",
            TestStatus.Skipped => "SKIP ",
            _ => "ERROR",
        };
        var flags = r.FlagStates.Count > 0 ? string.Join(" ", r.FlagStates) : "(no flags)";
        var line = $"[{label}] {r.ScenarioName} ({r.Duration.TotalMilliseconds:F0}ms) {flags}";
        return string.IsNullOrWhiteSpace(r.ErrorMessage) ? line : $"{line}\n        -> {r.ErrorMessage}";
    }
}
