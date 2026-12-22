using System;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A yes / no question in the shared window frame (<see cref="UIModal"/>): the title, the text and two buttons — OK
/// and Cancel, alike. OK, Enter or Space hides it and fires <see cref="Confirmed"/>; Cancel, Esc or a click past
/// the window only hides it. Top level, like Godot's dialog windows: it covers the whole screen wherever it is
/// added (also inside a container) and lies over the screen's other controls. Its texts are plain control texts
/// (English msgids, translated by Godot). The keys are taken in <c>_Input</c>, before the screen's own Esc.
/// </summary>
public partial class ConfirmDialog : Control
{
    private const int Width = 440;

    private readonly string _title;
    private readonly string _text;
    private readonly string _okText;
    private readonly string _cancelText;

    public ConfirmDialog(string title, string text, string okText, string cancelText)
    {
        _title = title;
        _text = text;
        _okText = okText;
        _cancelText = cancelText;
        TopLevel = true;
        Visible = false;
    }

    public event Action? Confirmed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        var column = UIModal.Build(this, new Vector2(Width, 0), Hide);
        column.AddChild(UIModal.Title(_title));
        column.AddChild(UITheme.Divider(UIModal.HeaderLineInset));

        var text = UIButtons.Label(_text, UITheme.Text, 16);
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(text);

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 12);
        column.AddChild(buttons);

        var ok = UIButtons.Create(_okText, 18);
        ok.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        ok.Pressed += Confirm;
        buttons.AddChild(ok);

        var cancel = UIButtons.Create(_cancelText, 18);
        cancel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        cancel.Pressed += Hide;
        buttons.AddChild(cancel);
    }

    public void Open()
    {
        Show();
    }

    public override void _Input(InputEvent @event)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Hide();
        }
        else if (@event.IsActionPressed("ui_accept", false, true))
        {
            // An exact match: Alt+Enter stays the fullscreen hotkey.
            GetViewport().SetInputAsHandled();
            Confirm();
        }
    }

    private void Confirm()
    {
        Hide();
        Confirmed?.Invoke();
    }
}
