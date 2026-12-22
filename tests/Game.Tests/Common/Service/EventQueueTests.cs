using Game.Game.Common.Service;
using NUnit.Framework;

namespace Game.Tests.Common.Service;

[TestFixture]
public class EventQueueTests
{
    private EventQueue<string> _queue = null!;

    [SetUp]
    public void SetUp()
    {
        _queue = new EventQueue<string>();
    }

    [Test]
    public void Drain_ReturnsWhatWasPushed_OldestFirst()
    {
        _queue.Push("first");
        _queue.Push("second");

        Assert.That(_queue.Drain(), Is.EqualTo(new[] { "first", "second" }));
    }

    [Test]
    public void Drain_EmptiesTheQueue()
    {
        _queue.Push("once");
        _queue.Drain();

        Assert.That(_queue.Drain(), Is.Empty);
    }

    [Test]
    public void Drain_WhatWasTakenIsNotChangedByALaterPush()
    {
        _queue.Push("first");
        var taken = _queue.Drain();

        _queue.Push("second");

        Assert.That(taken, Is.EqualTo(new[] { "first" }));
        Assert.That(_queue.Drain(), Is.EqualTo(new[] { "second" }));
    }
}
