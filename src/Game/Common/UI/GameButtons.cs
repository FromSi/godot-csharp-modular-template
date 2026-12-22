using System;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// How a game's own buttons answer a click at once: they act on the press, not the release, and a disabled one
/// says why at the pointer, in red, as every refusal (<see cref="FloatingText"/>) — not only in its tooltip, which
/// waits.
/// </summary>
public static class GameButtons
{
    // The reason is an English msgid or a translated text ("" says nothing), read at the click.
    public static void AnswerAtOnce(Button button, Func<string> reason)
    {
        button.ActionMode = BaseButton.ActionModeEnum.Press;
        button.GuiInput += inputEvent =>
        {
            if (button.Disabled
                && inputEvent is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                && reason() is { Length: > 0 } text)
            {
                FloatingText.AtPointer(button, text, UITheme.Error);
            }
        };
    }
}
