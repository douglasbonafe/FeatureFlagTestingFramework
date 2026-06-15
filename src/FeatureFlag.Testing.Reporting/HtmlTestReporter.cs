using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using System.Text;

namespace FeatureFlag.Testing.Reporting;

/// <summary>
/// Generates a self-contained, single-file HTML report with inline CSS.
/// Only ReportSuiteResultAsync produces output; ReportScenarioResultAsync is a no-op
/// because the suite result already contains all individual results.
/// </summary>
public sealed class HtmlTestReporter : ITestReporter
{
    private readonly string _filePath;

    public HtmlTestReporter(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path must not be null or whitespace.", nameof(filePath));

        _filePath = filePath;

        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
    }

    public Task ReportScenarioResultAsync(TestResult result, CancellationToken ct = default)
        => Task.CompletedTask; // Individual results are included in ReportSuiteResultAsync.

    public async Task ReportSuiteResultAsync(TestSuiteResult suite, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var html = BuildHtml(suite);
        await File.WriteAllTextAsync(_filePath, html, Encoding.UTF8, ct);
    }

    private static string BuildHtml(TestSuiteResult suite)
    {
        var sb = new StringBuilder();
        var generatedAt = DateTimeOffset.UtcNow.ToString("o");
        var statusColor = suite.IsSuccess ? "#2ecc71" : "#e74c3c";
        var statusLabel = suite.IsSuccess ? "PASSED" : "FAILED";

        sb.AppendLine($"""
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8"/>
<meta name="viewport" content="width=device-width, initial-scale=1.0"/>
<title>Feature Flag Test Report — {Escape(suite.SuiteName)}</title>
<style>
  *{{box-sizing:border-box;margin:0;padding:0}}
  body{{font-family:'Segoe UI',Arial,sans-serif;background:#f4f6f9;color:#2c3e50;padding:24px}}
  h1{{font-size:1.6rem;margin-bottom:4px}}
  h2{{font-size:1.1rem;margin:24px 0 8px;color:#555}}
  .header{{background:#fff;border-radius:8px;padding:20px 24px;box-shadow:0 1px 4px rgba(0,0,0,.08);margin-bottom:20px}}
  .badge{{display:inline-block;padding:4px 14px;border-radius:20px;font-weight:700;font-size:.9rem;color:#fff;background:{statusColor}}}
  .stats{{display:flex;gap:16px;flex-wrap:wrap;margin-top:14px}}
  .stat{{background:#f8f9fa;border-radius:6px;padding:10px 18px;min-width:100px;text-align:center}}
  .stat-value{{font-size:1.5rem;font-weight:700}}
  .stat-label{{font-size:.75rem;color:#888;text-transform:uppercase;letter-spacing:.5px}}
  .stat-pass .stat-value{{color:#27ae60}}
  .stat-fail .stat-value{{color:#e74c3c}}
  .stat-skip .stat-value{{color:#f39c12}}
  .stat-err  .stat-value{{color:#8e44ad}}
  table{{width:100%;border-collapse:collapse;background:#fff;border-radius:8px;overflow:hidden;box-shadow:0 1px 4px rgba(0,0,0,.08)}}
  th{{background:#34495e;color:#fff;padding:10px 14px;text-align:left;font-size:.85rem;text-transform:uppercase;letter-spacing:.4px}}
  td{{padding:10px 14px;font-size:.88rem;border-bottom:1px solid #eef0f3;vertical-align:top}}
  tr:last-child td{{border-bottom:none}}
  tr.pass{{background:#f0faf4}} tr.pass td:first-child{{border-left:4px solid #2ecc71}}
  tr.fail{{background:#fdf3f2}} tr.fail td:first-child{{border-left:4px solid #e74c3c}}
  tr.skip{{background:#fffbf0}} tr.skip td:first-child{{border-left:4px solid #f39c12}}
  tr.error{{background:#f9f0ff}} tr.error td:first-child{{border-left:4px solid #9b59b6}}
  .status-badge{{padding:2px 10px;border-radius:12px;font-size:.8rem;font-weight:600;color:#fff}}
  .status-pass{{background:#27ae60}} .status-fail{{background:#e74c3c}}
  .status-skip{{background:#e67e22}} .status-error{{background:#8e44ad}}
  .flag-tag{{display:inline-block;background:#e8f4fd;color:#2980b9;border-radius:10px;padding:1px 8px;font-size:.78rem;margin:2px 2px 2px 0}}
  .error-msg{{color:#c0392b;font-size:.82rem;margin-top:4px;font-style:italic}}
  .meta{{color:#aaa;font-size:.78rem;margin-top:10px}}
  .passrate{{font-size:1.2rem;font-weight:700;color:{statusColor}}}
</style>
</head>
<body>
<div class="header">
  <h1>Feature Flag Test Report</h1>
  <div style="margin-top:6px">
    <span class="badge">{statusLabel}</span>
    <span style="margin-left:12px;font-size:1rem;font-weight:600">{Escape(suite.SuiteName)}</span>
  </div>
  <div class="stats">
    <div class="stat"><div class="stat-value">{suite.TotalCount}</div><div class="stat-label">Total</div></div>
    <div class="stat stat-pass"><div class="stat-value">{suite.PassedCount}</div><div class="stat-label">Passed</div></div>
    <div class="stat stat-fail"><div class="stat-value">{suite.FailedCount}</div><div class="stat-label">Failed</div></div>
    <div class="stat stat-skip"><div class="stat-value">{suite.SkippedCount}</div><div class="stat-label">Skipped</div></div>
    <div class="stat stat-err"><div class="stat-value">{suite.ErrorCount}</div><div class="stat-label">Errors</div></div>
    <div class="stat"><div class="stat-value passrate">{suite.PassRate:F1}%</div><div class="stat-label">Pass Rate</div></div>
    <div class="stat"><div class="stat-value">{suite.TotalDuration.TotalSeconds:F2}s</div><div class="stat-label">Duration</div></div>
  </div>
  <div class="meta">
    Started: {suite.StartedAt:yyyy-MM-dd HH:mm:ss} UTC &nbsp;|&nbsp;
    Completed: {suite.CompletedAt:yyyy-MM-dd HH:mm:ss} UTC &nbsp;|&nbsp;
    Generated: {generatedAt}
  </div>
</div>

<h2>Scenario Results</h2>
<table>
<thead>
  <tr>
    <th>#</th>
    <th>Scenario</th>
    <th>Status</th>
    <th>Duration</th>
    <th>Flag States</th>
    <th>Error / Notes</th>
  </tr>
</thead>
<tbody>
""");

        var i = 0;
        foreach (var r in suite.Results)
        {
            i++;
            var rowClass = r.Status switch
            {
                TestStatus.Passed  => "pass",
                TestStatus.Failed  => "fail",
                TestStatus.Skipped => "skip",
                TestStatus.Error   => "error",
                _                  => ""
            };
            var badgeClass = r.Status switch
            {
                TestStatus.Passed  => "status-pass",
                TestStatus.Failed  => "status-fail",
                TestStatus.Skipped => "status-skip",
                TestStatus.Error   => "status-error",
                _                  => ""
            };

            var flagsHtml = r.FlagStates.Count > 0
                ? string.Join("", r.FlagStates.Select(f =>
                    $"<span class=\"flag-tag\">{Escape(f.FlagKey)}={Escape(f.IsEnabled ? "on" : "off")}{(f.Variant != null ? ":" + Escape(f.Variant) : "")}</span>"))
                : "<span style=\"color:#aaa\">—</span>";

            var errorHtml = string.IsNullOrWhiteSpace(r.ErrorMessage)
                ? ""
                : $"<div class=\"error-msg\">{Escape(r.ErrorMessage)}</div>";

            sb.AppendLine($"""
  <tr class="{rowClass}">
    <td>{i}</td>
    <td>{Escape(r.ScenarioName)}<div style="font-size:.75rem;color:#aaa">{Escape(r.ScenarioId)}</div></td>
    <td><span class="status-badge {badgeClass}">{r.Status}</span></td>
    <td>{r.Duration.TotalMilliseconds:F0}ms</td>
    <td>{flagsHtml}</td>
    <td>{errorHtml}</td>
  </tr>
""");
        }

        sb.AppendLine("""
</tbody>
</table>
</body>
</html>
""");

        return sb.ToString();
    }

    private static string Escape(string? text) =>
        string.IsNullOrEmpty(text)
            ? string.Empty
            : text.Replace("&", "&amp;")
                  .Replace("<", "&lt;")
                  .Replace(">", "&gt;")
                  .Replace("\"", "&quot;");
}
