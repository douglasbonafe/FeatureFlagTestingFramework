using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Reporting;

/// <summary>
/// Writes coloured test output to stdout.
/// Follows SRP: only responsible for console presentation.
/// </summary>
public sealed class ConsoleTestReporter : ITestReporter
{
    public Task ReportScenarioResultAsync(TestResult result, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        PrintScenario(result);
        return Task.CompletedTask;
    }

    public Task ReportSuiteResultAsync(TestSuiteResult suiteResult, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var totalMs = suiteResult.TotalDuration.TotalMilliseconds;
        const int Width = 60;
        var separator = new string('─', Width); // ─

        Console.WriteLine();
        Console.WriteLine(separator);
        Console.WriteLine($"  Suite: {suiteResult.SuiteName}");
        Console.WriteLine(separator);

        foreach (var result in suiteResult.Results)
        {
            ct.ThrowIfCancellationRequested();
            PrintScenario(result);
        }

        Console.WriteLine(separator);
        Console.Write($"  Total: {suiteResult.TotalCount}  ");
        WriteColored($"Passed: {suiteResult.PassedCount}", ConsoleColor.Green);
        Console.Write("  ");
        WriteColored($"Failed: {suiteResult.FailedCount}", ConsoleColor.Red);
        Console.Write("  ");
        WriteColored($"Skipped: {suiteResult.SkippedCount}", ConsoleColor.Yellow);
        Console.Write("  ");
        WriteColored($"Errors: {suiteResult.ErrorCount}", ConsoleColor.Magenta);
        Console.WriteLine();

        Console.WriteLine($"  Pass rate: {suiteResult.PassRate:F1}%  Duration: {totalMs:F0}ms");
        Console.WriteLine(separator);

        var prev = Console.ForegroundColor;
        Console.ForegroundColor = suiteResult.IsSuccess ? ConsoleColor.Green : ConsoleColor.Red;
        Console.WriteLine(suiteResult.IsSuccess ? "  SUITE PASSED" : "  SUITE FAILED");
        Console.ForegroundColor = prev;
        Console.WriteLine(separator);
        Console.WriteLine();

        return Task.CompletedTask;
    }

    // ── Private helpers ────────────────────────────────────────────

    private static void PrintScenario(TestResult result)
    {
        var (color, label) = result.Status switch
        {
            TestStatus.Passed  => (ConsoleColor.Green,   "PASS"),
            TestStatus.Failed  => (ConsoleColor.Red,     "FAIL"),
            TestStatus.Skipped => (ConsoleColor.Yellow,  "SKIP"),
            TestStatus.Error   => (ConsoleColor.Magenta, "ERROR"),
            _                  => (ConsoleColor.White,   "????")
        };

        var flags = result.FlagStates.Count > 0
            ? string.Join(", ", result.FlagStates.Select(f => f.ToString()))
            : "(no flags)";

        Console.Write("  [");
        WriteColored(label, color);
        Console.Write($"] {result.ScenarioName}");
        Console.Write($"  ({result.Duration.TotalMilliseconds:F0}ms)");
        Console.Write($"  flags: {flags}");

        if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
            Console.Write($"  >> {result.ErrorMessage}");

        Console.WriteLine();
    }

    private static void WriteColored(string text, ConsoleColor color)
    {
        var prev = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ForegroundColor = prev;
    }
}
