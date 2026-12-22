namespace Game.Game.Common.Enum;

/// <summary>
/// How <see cref="UI.Outline"/> outlines a picture.
/// </summary>
public enum OutlineStyle
{
    // No outline.
    None,

    // A solid line with a soft glow outward, slowly dimming (never out) and back: "pick this".
    Pulse,

    // A dashed line going slowly clockwise, no dimming: "this one is picked".
    March,
}
