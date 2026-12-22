using Game.Game.Common.Enum;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A small tag in a button's top-right corner with a count on it ("+3": things to take, news to read): a button's
/// plate (<see cref="UITheme.ButtonBox"/>) in small, the text in <see cref="UITheme.Highlight"/> with a dark
/// outline. Added as a child of the button; hidden while its text is empty.
/// </summary>
public partial class CornerBadge : PanelContainer
{
    private const int MinHeight = 16;
    // The room round the text (its outline included).
    private const int SideRoom = 5;
    private const int TopRoom = 1;
    private const int FontSize = 9;
    private const int OutlineSize = 2;

    private readonly Label _text;
    private readonly float _right;
    private readonly float _top;

    // right / top: where its top-right corner stands from the button's (it grows leftward with its text).
    public CornerBadge(float right, float top)
    {
        _right = right;
        _top = top;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        var tag = UITheme.ButtonBox(ButtonState.Normal);
        tag.SetContentMarginAll(TopRoom);
        tag.ContentMarginLeft = SideRoom;
        tag.ContentMarginRight = SideRoom;
        AddThemeStyleboxOverride("panel", tag);
        CustomMinimumSize = new Vector2(MinHeight, MinHeight);
        SetAnchorsPreset(LayoutPreset.TopRight);
        // Anything that widens it later (a theme, the font) widens it leftward too, away from the button's edge.
        GrowHorizontal = GrowDirection.Begin;

        _text = UIButtons.Outlined(UIButtons.Label("", UITheme.Highlight, FontSize));
        _text.AddThemeConstantOverride("outline_size", OutlineSize);
        _text.HorizontalAlignment = HorizontalAlignment.Center;
        _text.VerticalAlignment = VerticalAlignment.Center;
        AddChild(_text);
        // Whatever resizes the text (a new count, the theme or the font once in the tree) fits the tag anew.
        MinimumSizeChanged += Fit;
    }

    // The count ("" hides it).
    public void SetText(string text)
    {
        if (_text.Text == text)
        {
            return;
        }

        _text.Text = text;
        Visible = text != "";
        Fit();
    }

    // As big as its text, its top-right corner where it was asked for (narrower too: "+100" back to "+3").
    private void Fit()
    {
        var size = GetCombinedMinimumSize();
        OffsetLeft = _right - size.X;
        OffsetRight = _right;
        OffsetTop = _top;
        OffsetBottom = _top + size.Y;
    }
}
