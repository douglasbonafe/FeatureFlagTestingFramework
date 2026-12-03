using FeatureFlag.Testing.Core.Decorators;
using FeatureFlag.Testing.Core.Models;
using Microsoft.Extensions.Logging;

namespace FeatureFlag.Testing.Tests;

public sealed class LoggingDecoratorTests
{
    private sealed class ListLogger : ILogger
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception)));
    }

    [Theory]
    [InlineData(TestStatus.Passed, LogLevel.Information, "[PASS] Scripted")]
    [InlineData(TestStatus.Failed, LogLevel.Warning, "[Failed] Scripted: failed on call 1")]
    [InlineData(TestStatus.Error, LogLevel.Warning, "[Error] Scripted: error on call 1")]
    public async Task Logs_each_result_at_a_level_matching_its_status(TestStatus status, LogLevel level, string message)
    {
        var logger = new ListLogger();
        var decorator = new LoggingTestComponentDecorator(new ScriptedComponent(status), logger);

        var results = (await decorator.ExecuteAsync(new TestContext("c", []))).ToList();

        Assert.Equal(status, Assert.Single(results).Status);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(level, entry.Level);
        Assert.Equal(message, entry.Message);
    }
}
