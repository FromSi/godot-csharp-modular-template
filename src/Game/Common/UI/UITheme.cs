using Game.Game.Common.Enum;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// The look shared by every screen, in one place: the colors (dark greys, the text, the error red, the highlight
/// yellow) and the style boxes everything is drawn with — a button's plate in each state
/// (<see cref="ButtonBox"/>), a text field's (<see cref="FieldBox"/>), a window's frame
/// (<see cref="WindowFrame"/>), a small panel's and a tooltip's (<see cref="PanelFrame"/>,
/// <see cref="TooltipBox"/>), the line parting blocks (<see cref="Divider"/>). The shared
/// widgets (<see cref="UIButtons"/>, <see cref="UIModal"/>, <see cref="ConfirmDialog"/>, <see cref="CornerBadge"/>)
/// and <see cref="Create"/> take their styles only from these methods, so a game with a look of its own changes
/// this file alone: other colors, or pictures instead of the flat boxes (the methods return a
/// <see cref="StyleBox"/>: a <see cref="ScaledNinePatch"/> fits).
///
/// <see cref="Create"/> is a Godot theme with that look for the stock controls (buttons, drop-downs and their
/// lists, text fields, labels, tooltips): set it on a screen's root control and every child picks it up.
/// <see cref="Tooltips"/> is only the tooltip, for a screen that draws everything else itself.
/// </summary>
public static class UITheme
{
    private const int ButtonMarginX = 12;
    private const int ButtonMarginY = 6;
    private const int ButtonRadius = 4;
    private const int FieldMarginX = 8;
    private const int WindowBorder = 2;
    private const int WindowRadius = 8;
    private const int PanelRadius = 4;
    private const int PopupPadding = 4;
    private const int TooltipPadding = 8;
    private const int DividerThickness = 2;

    // What screens stand on; the dark outline of a text drawn over anything.
    public static readonly Color Background = new(0.12f, 0.12f, 0.12f);
    // A window's or a panel's inside and the line round it.
    public static readonly Color Panel = new(0.17f, 0.17f, 0.17f);
    public static readonly Color PanelBorder = new(0.34f, 0.34f, 0.34f);
    // Godot's own label color, for a label that must name its color.
    public static readonly Color Text = new(0.875f, 0.875f, 0.875f);
    // A text that can't be acted on now: a disabled button's.
    public static readonly Color MutedText = new(0.6f, 0.6f, 0.6f);
    // A control hint's ("Esc — cancel"): darker than the text, so it never competes with it.
    public static readonly Color HintText = new(0.5f, 0.5f, 0.5f);
    // A refusal or a failure: "Could not save the game", why a button can't be pressed.
    public static readonly Color Error = new(1f, 0.45f, 0.45f);
    // What the player should look at now: a mark, a frame, a progress bar's fill.
    public static readonly Color Highlight = new(1f, 0.85f, 0.2f);

    // A button's plate: lighter under the mouse, darker pressed, flat and dim disabled.
    private static readonly Color Button = new(0.25f, 0.25f, 0.25f);
    private static readonly Color HoveredButton = new(0.33f, 0.33f, 0.33f);
    private static readonly Color PressedButton = new(0.14f, 0.14f, 0.14f);
    private static readonly Color DisabledButton = new(0.19f, 0.19f, 0.19f);
    private static readonly Color ButtonBorder = new(0.42f, 0.42f, 0.42f);

    // A text field's inside: darker than anything it stands on, so it reads as a hollow to type into; flat and dim
    // when it can't be typed into.
    private static readonly Color Field = new(0.07f, 0.07f, 0.07f);
    private static readonly Color ReadOnlyField = new(0.15f, 0.15f, 0.15f);
    private static readonly Color ReadOnlyFieldBorder = new(0.26f, 0.26f, 0.26f);

    private static readonly (string Item, ButtonState State)[] ButtonStates =
    [
        ("normal", ButtonState.Normal),
        ("hover", ButtonState.Hover),
        ("pressed", ButtonState.Pressed),
        ("disabled", ButtonState.Disabled),
    ];

    private static readonly string[] ButtonTextColors =
    [
        "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color",
    ];

    // The theme of a screen built from stock controls.
    public static Theme Create()
    {
        var theme = new Theme();
        theme.SetColor("font_color", "Label", Text);

        foreach (var type in new[] { "Button", "OptionButton" })
        {
            foreach (var (item, state) in ButtonStates)
            {
                theme.SetStylebox(item, type, ButtonBox(state));
            }

            theme.SetStylebox("focus", type, new StyleBoxEmpty());
        }

        foreach (var type in new[] { "Button", "OptionButton", "CheckBox" })
        {
            foreach (var color in ButtonTextColors)
            {
                theme.SetColor(color, type, Text);
            }

            theme.SetColor("font_disabled_color", type, MutedText);
        }

        theme.SetStylebox("focus", "CheckBox", new StyleBoxEmpty());
        AddField(theme);
        // A drop-down's list: a small panel, the row under the pointer on a hovered button's plate.
        theme.SetStylebox("panel", "PopupMenu", PanelFrame(Panel, PopupPadding));
        theme.SetStylebox("hover", "PopupMenu", ButtonBox(ButtonState.Hover));
        theme.SetColor("font_color", "PopupMenu", Text);
        theme.SetColor("font_hover_color", "PopupMenu", Text);
        AddTooltip(theme);

        return theme;
    }

    public static Theme Tooltips()
    {
        var theme = new Theme();
        AddTooltip(theme);

        return theme;
    }

    // The same look on one button, wherever it stands (a screen without the theme too): UIButtons.Create.
    public static void StyleButton(Button button)
    {
        foreach (var (item, state) in ButtonStates)
        {
            button.AddThemeStyleboxOverride(item, ButtonBox(state));
        }

        button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());

        foreach (var color in ButtonTextColors)
        {
            button.AddThemeColorOverride(color, Text);
        }

        button.AddThemeColorOverride("font_disabled_color", MutedText);
    }

    // A button's plate in one state, with the room for its text.
    public static StyleBox ButtonBox(ButtonState state)
    {
        var box = state switch
        {
            ButtonState.Hover => Box(HoveredButton, ButtonBorder, 1, ButtonRadius),
            ButtonState.Pressed => Box(PressedButton, ButtonBorder, 1, ButtonRadius),
            ButtonState.Disabled => Box(DisabledButton, DisabledButton, 1, ButtonRadius),
            _ => Box(Button, ButtonBorder, 1, ButtonRadius),
        };

        box.ContentMarginLeft = box.ContentMarginRight = ButtonMarginX;
        box.ContentMarginTop = box.ContentMarginBottom = ButtonMarginY;

        return box;
    }

    // A text field's box in one state, with the room for its text (as tall as a button's). Godot draws the focused
    // one over the normal or the read-only one, so it is only the frame: where the typing goes.
    public static StyleBox FieldBox(FieldState state)
    {
        var box = state switch
        {
            FieldState.Focused => Box(Field, Highlight, 1, ButtonRadius),
            FieldState.ReadOnly => Box(ReadOnlyField, ReadOnlyFieldBorder, 1, ButtonRadius),
            _ => Box(Field, ButtonBorder, 1, ButtonRadius),
        };

        box.DrawCenter = state != FieldState.Focused;
        box.ContentMarginLeft = box.ContentMarginRight = FieldMarginX;
        box.ContentMarginTop = box.ContentMarginBottom = ButtonMarginY;

        return box;
    }

    // A window's frame (UIModal), `padding` between it and the content.
    public static StyleBox WindowFrame(int padding)
    {
        return Box(Panel, PanelBorder, WindowBorder, WindowRadius, padding);
    }

    // A small panel's frame (a card, a drop-down's list) over the given inside.
    public static StyleBox PanelFrame(Color background, int padding)
    {
        return Box(background, PanelBorder, 1, PanelRadius, padding);
    }

    // The tooltip's panel, almost opaque so it reads over anything — for a hand-made card shown at once instead of
    // after the tooltip delay too.
    public static StyleBox TooltipBox()
    {
        return PanelFrame(new Color(Background, 0.97f), TooltipPadding);
    }

    // A thin line parting blocks (a window's header from its content): across its container, `inset` short of each
    // end.
    public static Control Divider(int inset)
    {
        var line = new ColorRect
        {
            Color = PanelBorder,
            CustomMinimumSize = new Vector2(0, DividerThickness),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_left", inset);
        margin.AddThemeConstantOverride("margin_right", inset);
        margin.AddChild(line);

        return margin;
    }

    // A flat box of any colors, for what has no method above (a mark, a tag).
    public static StyleBoxFlat Box(Color background, Color border, int borderWidth = 1, int radius = 6, int margin = 8)
    {
        var style = new StyleBoxFlat { BgColor = background, BorderColor = border };
        style.SetBorderWidthAll(borderWidth);
        style.SetCornerRadiusAll(radius);
        style.SetContentMarginAll(margin);

        return style;
    }

    // A one-line text field: the placeholder quieter than the text but readable, the selection is the text's
    // colors swapped.
    private static void AddField(Theme theme)
    {
        theme.SetStylebox("normal", "LineEdit", FieldBox(FieldState.Normal));
        theme.SetStylebox("focus", "LineEdit", FieldBox(FieldState.Focused));
        theme.SetStylebox("read_only", "LineEdit", FieldBox(FieldState.ReadOnly));
        theme.SetColor("font_color", "LineEdit", Text);
        theme.SetColor("font_uneditable_color", "LineEdit", MutedText);
        theme.SetColor("font_placeholder_color", "LineEdit", HintText);
        theme.SetColor("font_selected_color", "LineEdit", Background);
        theme.SetColor("selection_color", "LineEdit", Text);
        theme.SetColor("caret_color", "LineEdit", Text);
    }

    private static void AddTooltip(Theme theme)
    {
        theme.SetStylebox("panel", "TooltipPanel", TooltipBox());
        theme.SetColor("font_color", "TooltipLabel", Text);
    }
}
