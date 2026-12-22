using System;

namespace Game.Game.Common.Domain.Observer;

/// <summary>
/// Base class for domain states that notify listeners about their own changes.
/// A concrete state extends it with a specific observer interface and calls
/// <see cref="Notify"/> whenever something changes.
///
/// The observers are kept in a private <see cref="ObserverList{TObserver}"/>, so they are never
/// serialized — an <see cref="ObservableState{TObserver}"/> can still be a plain saved POCO.
/// </summary>
public abstract class ObservableState<TObserver> : IObservableState<TObserver>
{
    private readonly ObserverList<TObserver> _observers = new();

    public void AddObserver(TObserver observer)
    {
        _observers.Add(observer);
    }

    public void RemoveObserver(TObserver observer)
    {
        _observers.Remove(observer);
    }

    protected void Notify(Action<TObserver> notification)
    {
        _observers.Notify(notification);
    }
}
