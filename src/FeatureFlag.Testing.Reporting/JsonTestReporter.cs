using System.Text.Json;
using System.Text.Json.Serialization;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Reporting;

/// <summary>
/// Appends JSON Lines to a file: one "scenario" record per result, then one "suite" record.
/// Easy to ingest into log pipelines or to diff between runs.
/// </summary>
public sealed class JsonTestReporter : ITestReporter
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public JsonTestReporter(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path must not be null or whitespace.", nameof(filePath));

        _filePath = filePath;
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
    }

    public async Task ReportSuiteResultAsync(TestSuiteResult suite, CancellationToken ct = default)
    {
        var lines = suite.Results.Select(r => JsonSerializer.Serialize(new
        {
            type = "scenario",
            suite = suite.SuiteName,
            id = r.ScenarioId,
            name = r.ScenarioName,
            status = r.Status,
            durationMs = Math.Round(r.Duration.TotalMilliseconds, 3),
            error = r.ErrorMessage,
            flags = r.FlagStates.Select(f => new { key = f.FlagKey, enabled = f.IsEnabled, variant = f.Variant }),
            logs = r.Logs,
        }, JsonOptions)).ToList();

        lines.Add(JsonSerializer.Serialize(new
        {
            type = "suite",
            suite = suite.SuiteName,
            startedAt = suite.StartedAt,
            completedAt = suite.CompletedAt,
            total = suite.TotalCount,
            passed = suite.PassedCount,
            failed = suite.FailedCount,
            skipped = suite.SkippedCount,
            errors = suite.ErrorCount,
            passRate = Math.Round(suite.PassRate, 2),
            success = suite.IsSuccess,
        }, JsonOptions));

        await _semaphore.WaitAsync(ct);
        try
        {
            await File.AppendAllLinesAsync(_filePath, lines, ct);
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
