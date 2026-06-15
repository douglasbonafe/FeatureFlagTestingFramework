using System.Text.Json;
using System.Text.Json.Serialization;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Reporting;

/// <summary>
/// Appends JSON-lines records to a file — one line per event.
/// Each record carries a UTC timestamp plus either a scenario or suite result.
/// Follows OCP: the file path is injected; the serialisation logic is sealed.
/// </summary>
public sealed class JsonTestReporter : ITestReporter
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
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

    public async Task ReportScenarioResultAsync(TestResult result, CancellationToken ct = default)
    {
        var entry = new
        {
            timestamp = DateTimeOffset.UtcNow,
            type = "scenario",
            scenarioResult = new
            {
                result.ScenarioId,
                result.ScenarioName,
                status = result.Status.ToString(),
                durationMs = result.Duration.TotalMilliseconds,
                result.ErrorMessage,
                flagStates = result.FlagStates.Select(f => new
                {
                    f.FlagKey,
                    f.IsEnabled,
                    f.Variant
                }),
                result.Logs,
                result.ExecutedAt
            }
        };

        await AppendLineAsync(JsonSerializer.Serialize(entry, JsonOptions), ct);
    }

    public async Task ReportSuiteResultAsync(TestSuiteResult suiteResult, CancellationToken ct = default)
    {
        var entry = new
        {
            timestamp = DateTimeOffset.UtcNow,
            type = "suite",
            suiteResult = new
            {
                suiteResult.SuiteName,
                suiteResult.StartedAt,
                suiteResult.CompletedAt,
                durationMs = suiteResult.TotalDuration.TotalMilliseconds,
                suiteResult.TotalCount,
                suiteResult.PassedCount,
                suiteResult.FailedCount,
                suiteResult.SkippedCount,
                suiteResult.ErrorCount,
                suiteResult.PassRate,
                suiteResult.IsSuccess
            }
        };

        await AppendLineAsync(JsonSerializer.Serialize(entry, JsonOptions), ct);
    }

    private async Task AppendLineAsync(string line, CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            await File.AppendAllTextAsync(_filePath, line + Environment.NewLine, ct);
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
