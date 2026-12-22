using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// The modal windows' guard against a double click's second press (Godot reports it as a press of its own, with
/// <c>DoubleClick</c> set). A window passes every mouse press through <see cref="Swallows"/> in its <c>_Input</c>, with
/// a number for what it shows at that moment: when the first press of a double click opened, closed or moved the
/// window on (or opened a question in it), the second press belongs to that click — it neither acts in the window nor
/// presses whatever lies under it, and the window marks it handled.
/// </summary>
public sealed class DoubleClickGuard
{
    private int _stateAtPress;

    // True for the second press of a double click while the window shows something else than at the press before.
    public bool Swallows(InputEvent inputEvent, int state)
    {
        if (inputEvent is not InputEventMouseButton { Pressed: true } button
            || button.ButtonIndex is not (MouseButton.Left or MouseButton.Right or MouseButton.Middle))
        {
            return false;
        }

        var swallows = button.DoubleClick && state != _stateAtPress;
        _stateAtPress = state;

        return swallows;
    }
}
