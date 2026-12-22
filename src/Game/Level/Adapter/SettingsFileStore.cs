using Game.Game.Common.Service;
using Game.Game.Settings.Service;
using System;

namespace Game.Game.Level.Adapter;

/// <summary>
/// The settings (Settings module) go to their own file through a <see cref="SaveService"/> over
/// the settings slot alone — apart from the game save, so New Game never resets them. A failed write is logged
/// (<c>logError</c>, the engine's log in the game): the choice holds until the game is closed and is gone after.
/// </summary>
public class SettingsFileStore : ISettingsStore
{
    private readonly SaveService _saveService;
    private readonly Action<string> _logError;

    public SettingsFileStore(SaveService saveService, Action<string> logError)
    {
        _saveService = saveService;
        _logError = logError;
    }

    public void Save()
    {
        if (!_saveService.Save())
        {
            _logError($"Could not write the settings file: {_saveService.LastFailure}");
        }
    }
}
