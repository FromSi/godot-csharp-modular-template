using Game.Game.Common.Domain;
using Game.Game.Common.Service.JsonConverter;
using Game.Game.Example.Domain;
using System;
using System.Collections.Generic;

namespace Game.Game.Level;

/// <summary>
/// The first save and the first load of a session are slow: the JSON library prepares itself for every type it meets
/// — a pause in the game, longer with every saved state. <see cref="Run"/> writes and reads one made-up state of
/// every saved kind, so that work is done while the menu is up, on a worker thread (the converter is safe to share
/// once the states are registered).
/// The samples are the converter's alone: no state of the game is read here. Every list, dictionary and nullable of
/// a sample holds something — an empty one would leave its item's type unprepared (SaveWarmUpTests checks it). A
/// new saved state gets a sample here, in the order of <c>GameLevel</c>'s slots.
/// </summary>
public static class SaveWarmUp
{
    public static void Run(IJsonConverterStateService converter)
    {
        converter.Deserialize(converter.Serialize(Samples()));
    }

    public static List<object?> Samples()
    {
        return
        [
            new IdState(),
            new NoteState { Text = "sample", ChangedAt = new DateTime(2000, 1, 1) },
        ];
    }
}
