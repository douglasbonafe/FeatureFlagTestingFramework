using System.Text.Json;
using FeatureFlag.Testing.Core.Models;
using FeatureFlag.Testing.Reporting;
using static FeatureFlag.Testing.Tests.Flags;

namespace FeatureFlag.Testing.Tests;

public sealed class ReportingTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fftf-" + Guid.NewGuid().ToString("N"));

    private static TestSuiteResult Sample() => new("Checkout <pricing>",
    [
        TestResult.Pass("p1", "free shipping", TimeSpan.FromMilliseconds(12), [On("checkout-v2")], ["quote ok"]),
        TestResult.Fail("p2", "<script>alert(1)</script>", TimeSpan.FromMilliseconds(3), [Off("checkout-v2"), On("payment-routing", "adyen")], [], "expected 0 but got 5.99"),
        TestResult.Skip("p3", "skipped one", [], "precondition"),
    ], DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddSeconds(1));

    [Fact]
    public async Task Json_reporter_writes_one_record_per_scenario_plus_a_suite_record()
    {
        var path = Path.Combine(_dir, "nested", "results.jsonl");
        await new JsonTestReporter(path).ReportSuiteResultAsync(Sample());

        var records = (await File.ReadAllLinesAsync(path)).Select(l => JsonDocument.Parse(l).RootElement).ToList();

        Assert.Equal(4, records.Count);
        Assert.Equal(["scenario", "scenario", "scenario", "suite"], records.Select(r => r.GetProperty("type").GetString()));
        var failed = records[1];
        Assert.Equal("failed", failed.GetProperty("status").GetString());
        Assert.Equal("expected 0 but got 5.99", failed.GetProperty("error").GetString());
        Assert.Equal("adyen", failed.GetProperty("flags")[1].GetProperty("variant").GetString());
        var suite = records[3];
        Assert.Equal(1, suite.GetProperty("passed").GetInt32());
        Assert.Equal(1, suite.GetProperty("failed").GetInt32());
        Assert.Equal(50.0, suite.GetProperty("passRate").GetDouble());
        Assert.False(suite.GetProperty("success").GetBoolean());
    }

    [Fact]
    public void Html_report_escapes_user_controlled_text()
    {
        var html = HtmlTestReporter.BuildHtml(Sample());

        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.Contains("Checkout &lt;pricing&gt;", html);
        Assert.Contains("payment-routing=on:adyen", html);
        Assert.Contains(">FAILED<", html);
    }

    [Fact]
    public async Task Console_reporter_prints_status_flags_error_and_totals()
    {
        var output = new StringWriter();
        await new ConsoleTestReporter(output).ReportSuiteResultAsync(Sample());
        var text = output.ToString();

        Assert.Contains("[PASS ] free shipping (12ms) [checkout-v2=on]", text);
        Assert.Contains("-> expected 0 but got 5.99", text);
        Assert.Contains("Total: 3  Passed: 1  Failed: 1  Skipped: 1  Errors: 0  Pass rate: 50.0%", text);
        Assert.Contains("SUITE FAILED", text);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }
}
