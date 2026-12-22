using Game.Game.Common.Domain.Observer;
using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Tests.Common.Domain;

[TestFixture]
public class ObserverListTests
{
    private interface IPingObserver
    {
        void OnPing();
    }

    private class SpyObserver : IPingObserver
    {
        private readonly List<string> _calls;
        private readonly string _name;
        private readonly Action? _onPing;

        public SpyObserver(List<string> calls, string name, Action? onPing = null)
        {
            _calls = calls;
            _name = name;
            _onPing = onPing;
        }

        public void OnPing()
        {
            _calls.Add(_name);
            _onPing?.Invoke();
        }
    }

    private ObserverList<IPingObserver> _observers = null!;
    private List<string> _calls = null!;

    [SetUp]
    public void SetUp()
    {
        _observers = new ObserverList<IPingObserver>();
        _calls = [];
    }

    [Test]
    public void Notify_TellsEveryObserverInTheOrderAdded()
    {
        _observers.Add(new SpyObserver(_calls, "first"));
        _observers.Add(new SpyObserver(_calls, "second"));

        _observers.Notify(observer => observer.OnPing());

        Assert.That(_calls, Is.EqualTo(new[] { "first", "second" }));
    }

    [Test]
    public void Add_TheSameObserverTwice_TellsItOnce()
    {
        var observer = new SpyObserver(_calls, "only");
        _observers.Add(observer);
        _observers.Add(observer);

        _observers.Notify(listener => listener.OnPing());

        Assert.That(_calls, Is.EqualTo(new[] { "only" }));
    }

    [Test]
    public void Remove_StopsTellingTheObserver()
    {
        var observer = new SpyObserver(_calls, "gone");
        _observers.Add(observer);
        _observers.Remove(observer);

        _observers.Notify(listener => listener.OnPing());

        Assert.That(_calls, Is.Empty);
    }

    [Test]
    public void Notify_AnObserverRemovesItself_TheRestAreStillTold()
    {
        SpyObserver first = null!;
        first = new SpyObserver(_calls, "first", () => _observers.Remove(first));
        _observers.Add(first);
        _observers.Add(new SpyObserver(_calls, "second"));

        _observers.Notify(observer => observer.OnPing());
        _observers.Notify(observer => observer.OnPing());

        Assert.That(_calls, Is.EqualTo(new[] { "first", "second", "second" }));
    }

    [Test]
    public void Notify_AnObserverRemovesALaterOne_ThatOneIsNotTold()
    {
        var second = new SpyObserver(_calls, "second");
        _observers.Add(new SpyObserver(_calls, "first", () => _observers.Remove(second)));
        _observers.Add(second);

        _observers.Notify(observer => observer.OnPing());

        Assert.That(_calls, Is.EqualTo(new[] { "first" }));
    }

    [Test]
    public void Notify_AnObserverAddsAnother_TheNewOneIsToldFromTheNextTime()
    {
        var late = new SpyObserver(_calls, "late");
        _observers.Add(new SpyObserver(_calls, "first", () => _observers.Add(late)));

        _observers.Notify(observer => observer.OnPing());
        Assert.That(_calls, Is.EqualTo(new[] { "first" }));

        _observers.Notify(observer => observer.OnPing());
        Assert.That(_calls, Is.EqualTo(new[] { "first", "first", "late" }));
    }
}
