using System.Collections.Generic;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// Loads a big texture sheet ahead of its first use: <see cref="Request"/> hands it to Godot's threaded loader (a
/// worker thread reads and imports it while the menu is up), <see cref="Load{T}"/> takes it from there — waiting for
/// the rest if it is still loading — or, never requested or failed there, loads it at once as <c>GD.Load</c> does.
/// The caller keeps what it gets (a taken load is the loader's no more). <see cref="ReleaseAll"/> takes, at exit, the
/// loads nobody took: Godot drops such a load without freeing it ("ObjectDB instances were leaked at exit").
/// </summary>
public static class ArtLoader
{
    private static readonly HashSet<string> Pending = [];

    public static void Request(string path)
    {
        if (ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InvalidResource)
        {
            ResourceLoader.LoadThreadedRequest(path);
            Pending.Add(path);
        }
    }

    public static T Load<T>(string path) where T : Resource
    {
        var status = ResourceLoader.LoadThreadedGetStatus(path);
        T? loaded = null;
        Pending.Remove(path);

        if (status is ResourceLoader.ThreadLoadStatus.InProgress or ResourceLoader.ThreadLoadStatus.Loaded)
        {
            loaded = ResourceLoader.LoadThreadedGet(path) as T;
        }

        return loaded ?? GD.Load<T>(path);
    }

    public static void ReleaseAll()
    {
        // Only a finished load: one still in progress would hold the exit up, a failed one has nothing to take.
        foreach (var path in Pending)
        {
            if (ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.Loaded)
            {
                ResourceLoader.LoadThreadedGet(path)?.Dispose();
            }
        }

        Pending.Clear();
    }
}
