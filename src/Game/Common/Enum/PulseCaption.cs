namespace Game.Game.Common.Enum;

/// <summary>
/// Where the caption ("LMB" / "RMB") of a <see cref="UI.PointerPulse"/> sits relative to the control it points at.
/// </summary>
public enum PulseCaption
{
    // Centered just above (a button, a cell of a grid: the caption doesn't cover it).
    Above,

    // Centered just below (when something else stands above the control).
    Below,

    // Inside, centered at the bottom (a big card whose sides are taken).
    Inside,

    // Inside the bottom-left corner (a card whose right side is taken).
    InsideLeft,

    // Just right of it, centered (buttons stacked one under another, the last icon of a row).
    Right,

    // Just left of it, centered (an icon another one stands right of).
    Left,
}
