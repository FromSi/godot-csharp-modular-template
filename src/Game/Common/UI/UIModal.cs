using System;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// The frame of a modal window: a dim <see cref="ClickCatcher"/> over the whole screen (a click past the window
/// closes it) and a centered panel in the window frame of <see cref="UITheme"/>.
/// </summary>
public static class UIModal
{
    // The line under a header stops this short of each side.
    public const int HeaderLineInset = 6;

    private const int TitleFontSize = 24;
    private const int Padding = 16;

    private static readonly Color Dim = new(0, 0, 0, 0.6f);

    // Fills the owner (a full-rect control) and returns the panel's column for the content. The panel is at least
    // `size` (0 — as small as its content).
    public static VBoxContainer Build(Control owner, Vector2 size, Action onClose)
    {
        var catcher = new ClickCatcher(Dim);
        catcher.Clicked += onClose;
        owner.AddChild(catcher);

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        owner.AddChild(center);

        // The panel takes the clicks on its own empty places: they are not clicks past the window.
        var panel = new PanelContainer { CustomMinimumSize = size, MouseFilter = Control.MouseFilterEnum.Stop };
        panel.AddThemeStyleboxOverride("panel", UITheme.WindowFrame(Padding));
        center.AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        panel.AddChild(column);

        return column;
    }

    // A header row: a big title, an optional extra control right after it, a spacer, an optional trailing control
    // and the "Close" button at the end; a line under it.
    public static void Header(VBoxContainer column, string title, Action onClose, Control? extra = null,
        Control? trailing = null)
    {
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 16);
        column.AddChild(header);

        header.AddChild(Title(title));

        if (extra != null)
        {
            extra.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            header.AddChild(extra);
        }

        var spacer = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        header.AddChild(spacer);

        if (trailing != null)
        {
            trailing.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            header.AddChild(trailing);
        }

        var close = UIButtons.Create("Close");
        close.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        close.Pressed += onClose;
        header.AddChild(close);

        column.AddChild(UITheme.Divider(HeaderLineInset));
    }

    // A window's title, for a window without the "Close" button (a question).
    public static Label Title(string title)
    {
        return UIButtons.Label(title, UITheme.Text, TitleFontSize);
    }
}
