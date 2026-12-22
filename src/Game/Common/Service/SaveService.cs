using Game.Game.Common.Enum;
using Game.Game.Common.Service.FileHandler;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Game.Common.Service;

/// <summary>
/// Central persistence: writes every <see cref="IStateSlot"/> to a single file and restores them.
/// Module services do NOT do file I/O themselves — they own in-memory state, this service owns
/// saving. The slot list (built in <c>GameLevel</c>) defines what is saved and in which order;
/// a load is applied only if the file has exactly one state of the right type per slot, so a
/// broken or outdated save never leaves the game half-loaded. When the file is missing or doesn't match, the save
/// that was cut off while replacing it is read instead (the same check applies to it) and, once loaded, moved into
/// the file's place: a write starts by writing over it, and it is the only copy.
/// <see cref="Save"/> never throws: whatever goes wrong, it answers <c>false</c> and keeps the reason in
/// <see cref="LastFailure"/>.
/// </summary>
public class SaveService
{
    private readonly string _savePath;
    private readonly IJsonStateFileHandlerService _fileHandlerService;
    private readonly IReadOnlyList<IStateSlot> _slots;
    // The game was loaded from the cut-off save and that file is not in place yet: no write before it is.
    private bool _isUnfinishedLoaded;

    public SaveService(
        string savePath,
        IJsonStateFileHandlerService fileHandlerService,
        IReadOnlyList<IStateSlot> slots
    )
    {
        _savePath = savePath;
        _fileHandlerService = fileHandlerService;
        _slots = slots;
    }

    // True when Load() would succeed: the file exists, parses and matches the slots. A broken,
    // outdated or foreign (debug/release) save counts as no save.
    public bool CanLoad()
    {
        return ReadMatching(out _) != null;
    }

    // Why the last Save() answered false (for the log); empty after a good one.
    public string LastFailure { get; private set; } = "";

    // False when the file could not be written (no access, full disk) or the states could not be turned into text
    // (a NaN in a number); the old save stays intact.
    public bool Save()
    {
        try
        {
            var error = FinishUnfinished();

            if (error == FileError.Ok)
            {
                error = _fileHandlerService.Store(_slots.Select(slot => (object?)slot.Current()).ToList(), _savePath);
            }

            LastFailure = error == FileError.Ok ? "" : error.ToString();
        }
        catch (Exception exception)
        {
            LastFailure = exception.GetType().Name + ": " + exception.Message;
        }

        return LastFailure == "";
    }

    public bool Load()
    {
        var data = ReadMatching(out var isUnfinished);

        if (data == null)
        {
            return false;
        }

        for (var i = 0; i < _slots.Count; i++)
        {
            _slots[i].Restore(data[i]!);
        }

        // Checked and loaded: now it is the save. A move that fails is tried again before the next write.
        _isUnfinishedLoaded = isUnfinished;
        FinishUnfinished();

        return true;
    }

    // Moves the cut-off save the game was loaded from into the file's place; Ok when there is nothing to move.
    private FileError FinishUnfinished()
    {
        if (!_isUnfinishedLoaded)
        {
            return FileError.Ok;
        }

        var error = _fileHandlerService.FinishUnfinished(_savePath);
        _isUnfinishedLoaded = error != FileError.Ok;

        return error;
    }

    private List<object?>? ReadMatching(out bool isUnfinished)
    {
        var data = Matching(_fileHandlerService.Load(_savePath));
        isUnfinished = data == null;

        return data ?? Matching(_fileHandlerService.LoadUnfinished(_savePath));
    }

    // The states, or null unless there is exactly one state of the right type per slot.
    private List<object?>? Matching(List<object?> data)
    {
        var matches = data.Count == _slots.Count
            && data.Zip(_slots).All(pair => pair.Second.StateType.IsInstanceOfType(pair.First));

        return matches ? data : null;
    }
}
