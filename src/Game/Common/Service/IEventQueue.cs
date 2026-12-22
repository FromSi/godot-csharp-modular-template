using System.Collections.Generic;

namespace Game.Game.Common.Service;

/// <summary>
/// What happened since the last look, kept until someone takes it: services <see cref="Push"/> the events of a
/// step (a tick of a simulation), the UI takes them all once a frame with <see cref="Drain"/> and shows them
/// (a floating text, a sound). Not saved. Unlike an observer, the one who pushes calls nobody: the events wait,
/// in order, for a reader who comes when it is ready, and each is read once.
/// </summary>
public interface IEventQueue<T>
{
    void Push(T item);

    // Everything pushed since the last call, oldest first; the queue is empty after it.
    IReadOnlyList<T> Drain();
}
