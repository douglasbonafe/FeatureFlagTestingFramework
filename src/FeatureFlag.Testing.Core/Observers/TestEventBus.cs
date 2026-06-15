using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Observers;

/// <summary>
/// Central event bus — implements both Observer (ITestEventNotifier) and
/// Subject (notification dispatch) roles. Thread-safe via lock.
/// </summary>
public sealed class TestEventBus : ITestEventNotifier, ITestEventObserver
{
    private readonly List<ITestEventObserver> _observers = [];
    private readonly Lock _lock = new();

    public void Subscribe(ITestEventObserver observer)
    {
        lock (_lock) _observers.Add(observer);
    }

    public void Unsubscribe(ITestEventObserver observer)
    {
        lock (_lock) _observers.Remove(observer);
    }

    public async Task OnScenarioStartedAsync(string scenarioId, string scenarioName, IReadOnlyList<FeatureFlagState> flagStates)
    {
        foreach (var observer in GetObservers())
            await observer.OnScenarioStartedAsync(scenarioId, scenarioName, flagStates);
    }

    public async Task OnScenarioCompletedAsync(TestResult result)
    {
        foreach (var observer in GetObservers())
            await observer.OnScenarioCompletedAsync(result);
    }

    public async Task OnSuiteStartedAsync(string suiteName)
    {
        foreach (var observer in GetObservers())
            await observer.OnSuiteStartedAsync(suiteName);
    }

    public async Task OnSuiteCompletedAsync(TestSuiteResult suiteResult)
    {
        foreach (var observer in GetObservers())
            await observer.OnSuiteCompletedAsync(suiteResult);
    }

    private IReadOnlyList<ITestEventObserver> GetObservers()
    {
        lock (_lock) return [.._observers];
    }
}
