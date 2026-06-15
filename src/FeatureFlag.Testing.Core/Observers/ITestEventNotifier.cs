using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Observers;

/// <summary>
/// Observable side of the Observer pattern (GoF).
/// The event bus implements this to manage subscriptions.
/// </summary>
public interface ITestEventNotifier
{
    void Subscribe(ITestEventObserver observer);
    void Unsubscribe(ITestEventObserver observer);
}
