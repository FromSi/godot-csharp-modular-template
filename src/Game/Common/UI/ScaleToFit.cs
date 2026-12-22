using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// Holds one control (given once) at its natural size, scaled down as a whole (never up, and no smaller than a
/// tenth) when the box is lower or narrower than that; the content is as wide as the box and placed from top to bottom
/// by a share of the room left: centered, kept at the top (a side panel's body under its header) or at the bottom
/// (rows standing on a picture's ground). The box asks for no size of its own: the frame around it gives the size,
/// the content follows — it never pushes the layout past the screen's margins. Take it for a block that must stay
/// whole at any window size, where scrolling or wrapping is not wanted.
/// </summary>
public partial class ScaleToFit : Control
{
    private readonly Control _content;
    // The share of the room left over the content: 0 at the top, 0.5 centered, 1 at the bottom.
    private readonly float _verticalShare;

    // A side panel's body under its header (a grid of cards, a tree of steps): centered across, kept at the top,
    // scaled down to the room the header leaves, which it fills.
    public static ScaleToFit UnderHeader(Control content)
    {
        var centered = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centered.AddChild(content);

        return new ScaleToFit(centered, 0) { SizeFlagsVertical = SizeFlags.ExpandFill };
    }

    // verticalShare: where the content stands when there is room left over it — 0 at the top, 0.5 centered, 1 at the
    // bottom.
    public ScaleToFit(Control content, float verticalShare = 0.5f)
    {
        _content = content;
        _verticalShare = verticalShare;
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(content);
        Resized += Fit;
        content.MinimumSizeChanged += Fit;
    }

    private void Fit()
    {
        var available = Size;
        var natural = _content.GetCombinedMinimumSize();

        if (available.X <= 0 || available.Y <= 0 || natural.Y <= 0)
        {
            return;
        }

        // A content that asks for no width is fitted by its height alone.
        var byWidth = natural.X > 0 ? available.X / natural.X : 1f;
        var scale = Mathf.Clamp(Mathf.Min(available.Y / natural.Y, byWidth), 0.1f, 1f);
        _content.Scale = new Vector2(scale, scale);
        _content.Size = new Vector2(available.X / scale, natural.Y);
        var top = (available.Y - natural.Y * scale) * _verticalShare;
        _content.Position = new Vector2(0, top);
    }
}
