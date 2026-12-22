namespace Game.Game.Settings.UI.Observer;

/// <summary>
/// UI → Level: the settings screen was closed ("Close", Esc, a click past the window).
/// </summary>
public interface ISettingsUIObserver
{
    void OnSettingsClosed();
}
