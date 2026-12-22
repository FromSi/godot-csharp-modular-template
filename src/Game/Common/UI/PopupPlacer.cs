using Game.Game.Common.Domain;
using Godot;
using Numerics = System.Numerics;

namespace Game.Game.Common.UI;

/// <summary>
/// Puts a card next to what it belongs to: applies <see cref="PopupPlacement"/> to a <see cref="Control"/>. The
/// card is a child of a full-screen node (not of a container, which would lay it out itself) and already has its
/// content, so its size is known. The math lives in <see cref="PopupPlacement"/> and is tested there.
/// </summary>
public static class PopupPlacer
{
    public const float Gap = 8;
    public const float SmallestScale = 0.5f;

    // Right of the anchor (its rectangle on screen, e.g. GetGlobalRect() of a button), or left of it when the right
    // side has no room; never closer than the gap to the screen's edges. A card bigger than the screen is scaled
    // down to fit whole, but not below `smallestScale`.
    public static void Beside(Control card, Rect2 anchor, float gap = Gap, float smallestScale = SmallestScale)
    {
        var bounds = card.GetViewportRect().Grow(-gap);
        var size = card.Size.Max(card.GetCombinedMinimumSize());
        var scale = PopupPlacement.FitScale(ToNumerics(size), ToNumerics(bounds.Size), smallestScale);
        var position = PopupPlacement.Beside(ToRect(anchor), ToNumerics(size * scale), ToRect(bounds), gap);

        card.Scale = new Vector2(scale, scale);
        card.GlobalPosition = new Vector2(position.X, position.Y);
    }

    private static Rect ToRect(Rect2 rect)
    {
        return new Rect(ToNumerics(rect.Position), ToNumerics(rect.Size));
    }

    private static Numerics.Vector2 ToNumerics(Vector2 vector)
    {
        return new Numerics.Vector2(vector.X, vector.Y);
    }
}
