using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// Labels of panels and cards: font sizes, one-line / wrapped / hint labels that ignore the mouse, and setters
/// that touch the label only when the value changed (for panels refreshed many times a second).
/// </summary>
public static class PanelText
{
    // A control hint's: the smallest that still reads (6 px doesn't).
    public const int Tiny = 9;
    public const int Small = 12;
    public const int Normal = 14;
    public const int Large = 16;
    public const int Title = 18;

    // A control hint ("RMB — take", "Esc — cancel", "LMB — fill"): tiny and dark, at the right of its line (a card's
    // bottom right corner, as games put them), centered across a row; never cut (it is short). The text is an English
    // msgid the label translates.
    public static Label Hint(string text)
    {
        return Hint(text, UITheme.HintText);
    }

    // The same in another color (a hover card's hint line keeps its own).
    public static Label Hint(string text, Color color)
    {
        var label = Line(text, Tiny, color);
        label.ClipText = false;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
        label.HorizontalAlignment = HorizontalAlignment.Right;
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;

        return label;
    }

    // A one-line label; long text is cut with an ellipsis so it never widens its container.
    public static Label Line(string text, int fontSize, Color color)
    {
        var label = new Label
        {
            Text = text,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);

        return label;
    }

    // A label that wraps by words to the width of its container.
    public static Label Wrapped(string text, int fontSize, Color color)
    {
        var label = new Label
        {
            Text = text,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);

        return label;
    }

    public static void Set(Label label, string text)
    {
        if (label.Text != text)
        {
            label.Text = text;
        }
    }

    public static void Set(Label label, string text, Color color)
    {
        Set(label, text);

        if (label.GetThemeColor("font_color") != color)
        {
            label.AddThemeColorOverride("font_color", color);
        }
    }

    public static void SetVisible(CanvasItem item, bool isVisible)
    {
        if (item.Visible != isVisible)
        {
            item.Visible = isVisible;
        }
    }

    // Every control under the node stops taking the mouse (the card or panel above handles it) — except buttons,
    // which must stay clickable inside the card.
    public static void IgnoreMouse(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is Control control and not BaseButton)
            {
                control.MouseFilter = Control.MouseFilterEnum.Ignore;
            }

            IgnoreMouse(child);
        }
    }
}
