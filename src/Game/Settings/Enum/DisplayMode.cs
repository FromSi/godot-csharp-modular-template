namespace Game.Game.Settings.Enum;

/// <summary>
/// How the game window is shown. Fullscreen is borderless at the screen's own size, so the
/// chosen resolution applies only to a window. Saved by name (a file of an older build holds the
/// number, still read): never rename, remove or reorder a member — append new ones at the end.
/// </summary>
public enum DisplayMode
{
    Windowed,
    Fullscreen,
}
