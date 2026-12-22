using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// The text buttons and labels of the game's windows, in the shared look (<see cref="UITheme"/>): a button that
/// looks the same on any screen and never takes the keyboard focus, a colored label that ignores the mouse, and
/// the dark outline that keeps a text readable over a picture or a bright plate.
/// </summary>
public static class UIButtons
{
    public const int OutlineSize = 4;

    public static Button Create(string text, int fontSize = 15)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", fontSize);
        UITheme.StyleButton(button);

        return button;
    }

    public static Label Label(string text, Color color, int fontSize = 15)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeFontSizeOverride("font_size", fontSize);

        return label;
    }

    // A dark line round the label's text, so it reads over anything (a picture, a button's plate, a bright fill).
    public static Label Outlined(Label label)
    {
        label.AddThemeColorOverride("font_outline_color", UITheme.Background);
        label.AddThemeConstantOverride("outline_size", OutlineSize);

        return label;
    }
}
