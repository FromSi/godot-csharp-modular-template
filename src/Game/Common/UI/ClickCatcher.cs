using System;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// The area behind something that closes on a click past it (a window, a menu, a card): covers its parent, takes
/// the mouse so nothing under it is pressed, and raises <see cref="Clicked"/> on a press of the left, right or
/// middle button — the wheel and a move over it don't count. Add it first, what it stands behind after it. With a
/// color it also dims what is under it.
/// </summary>
public partial class ClickCatcher : Control
{
    private readonly Color? _dim;

    public event Action? Clicked;

    public ClickCatcher(Color? dim = null)
    {
        _dim = dim;
        MouseFilter = MouseFilterEnum.Stop;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Draw()
    {
        if (_dim is { } color)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), color);
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton
            {
                Pressed: true,
                ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle,
            })
        {
            return;
        }

        AcceptEvent();
        Clicked?.Invoke();
    }
}
