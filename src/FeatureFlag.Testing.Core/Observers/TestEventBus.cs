using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Observers;

/// <summary>
/// Subject in the Observer pattern: fans each lifecycle event out to every subscriber,
/// in subscription order. Subscription changes are thread-safe.
/// </summary>
public sealed class TestEventBus : ITestEventNotifier, ITestEventObserver
{
    private readonly List<ITestEventObserver> _observers = [];
    private readonly object _gate = new();

    public void Subscribe(ITestEventObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        lock (_gate) _observers.Add(observer);
    }

    public void Unsubscribe(ITestEventObserver observer)
    {
        lock (_gate) _observers.Remove(observer);
    }

    public async Task OnSuiteStartedAsync(string suiteName)
    {
        foreach (var observer in Snapshot())
            await observer.OnSuiteStartedAsync(suiteName);
    }

    public async Task OnScenarioCompletedAsync(TestResult result)
    {
        foreach (var observer in Snapshot())
            await observer.OnScenarioCompletedAsync(result);
    }

    public async Task OnSuiteCompletedAsync(TestSuiteResult suiteResult)
    {
        foreach (var observer in Snapshot())
            await observer.OnSuiteCompletedAsync(suiteResult);
    }

    private ITestEventObserver[] Snapshot()
    {
        lock (_gate) return [.. _observers];
    }
}
