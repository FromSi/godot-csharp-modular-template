using System.Collections.Generic;

namespace Game.Game.Common.Service;

public class EventQueue<T> : IEventQueue<T>
{
    private readonly List<T> _items = [];

    public void Push(T item)
    {
        _items.Add(item);
    }

    public IReadOnlyList<T> Drain()
    {
        var items = _items.ToArray();
        _items.Clear();

        return items;
    }
}
