using System.Numerics;

namespace Game.Game.Common.Domain;

/// <summary>
/// A rectangle without the engine (top-left corner and size), for layout math that is tested:
/// <see cref="PopupPlacement"/>.
/// </summary>
public readonly record struct Rect(Vector2 Position, Vector2 Size)
{
    public Vector2 End => Position + Size;
}
