using System;
using System.Numerics;

namespace Game.Game.Common.Domain;

/// <summary>
/// Where a card that pops up next to something goes (a hint beside an icon, a menu beside a button), as plain
/// math: the caller gives rectangles in one coordinate space and gets the card's top-left corner back. The bounds
/// are the area the card must stay in — the screen already shrunk by the margin wanted at its edges.
/// </summary>
public static class PopupPlacement
{
    // Right of the anchor, tops level; when it would cross the right bound — left of the anchor; then moved back
    // inside the bounds (a card bigger than the bounds starts at their top-left corner).
    public static Vector2 Beside(Rect anchor, Vector2 size, Rect bounds, float gap)
    {
        var x = anchor.End.X + gap;

        if (x + size.X > bounds.End.X)
        {
            x = anchor.Position.X - gap - size.X;
        }

        return Inside(new Vector2(x, anchor.Position.Y), size, bounds);
    }

    // The nearest position where a card of this size is wholly inside the bounds.
    public static Vector2 Inside(Vector2 position, Vector2 size, Rect bounds)
    {
        return new Vector2(
            Math.Clamp(position.X, bounds.Position.X, Math.Max(bounds.Position.X, bounds.End.X - size.X)),
            Math.Clamp(position.Y, bounds.Position.Y, Math.Max(bounds.Position.Y, bounds.End.Y - size.Y)));
    }

    // The scale at which a card of this size fits the available room whole: never above 1 (a card is not blown
    // up) and not below `smallest` (smaller, it can't be read — then it is cut instead).
    public static float FitScale(Vector2 size, Vector2 available, float smallest)
    {
        var scale = Math.Min(Ratio(available.X, size.X), Ratio(available.Y, size.Y));

        return Math.Clamp(scale, Math.Min(smallest, 1f), 1f);
    }

    private static float Ratio(float available, float size)
    {
        return size <= 0 ? 1f : available / size;
    }
}
