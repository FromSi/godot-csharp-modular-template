using System;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A five-pointed star drawn as a polygon, as big as a text of this font size beside it: a mark of the best, the
/// goal, a favourite. Not the "★" character — a font without that glyph makes the engine look through the system's
/// fonts for it in every text holding one (milliseconds a label). Takes the mouse only when its tooltip is wanted
/// (set <see cref="Control.MouseFilter"/>).
/// </summary>
public partial class StarMark : Control
{
    // The inner corners' distance from the middle, a share of the points'.
    private const float InnerShare = 0.45f;

    private readonly Color _color;

    public StarMark(Color color, int fontSize)
    {
        _color = color;
        CustomMinimumSize = new Vector2(fontSize, fontSize);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _Draw()
    {
        var middle = Size / 2;
        var radius = Mathf.Min(Size.X, Size.Y) / 2;
        var corners = new Vector2[10];

        for (var index = 0; index < corners.Length; index++)
        {
            var angle = -MathF.PI / 2 + index * MathF.PI / 5;
            var distance = index % 2 == 0 ? radius : radius * InnerShare;
            corners[index] = middle + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
        }

        DrawColoredPolygon(corners, _color);
    }
}
