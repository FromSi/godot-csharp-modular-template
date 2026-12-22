using System;
using System.Collections.Generic;

namespace Game.Game.Common.Domain.Observer;

/// <summary>
/// A list of listeners with one way to tell them all — for a publisher that can't extend
/// <see cref="ObservableState{TObserver}"/> (a Godot node, the level): it keeps one as a field and
/// forwards its own <c>AddObserver</c> to it.
///
/// An observer is listed once. <see cref="Notify"/> walks a copy, so an observer may add or remove
/// anyone (itself too) while being told: one removed in the middle is not told any more, one added
/// is told from the next notification on.
/// </summary>
public sealed class ObserverList<TObserver>
{
    private readonly List<TObserver> _observers = [];

    public void Add(TObserver observer)
    {
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    public void Remove(TObserver observer)
    {
        _observers.Remove(observer);
    }

    public void Notify(Action<TObserver> notification)
    {
        foreach (var observer in _observers.ToArray())
        {
            if (_observers.Contains(observer))
            {
                notification(observer);
            }
        }
    }
}
