using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// Shows a node for a few drawn frames and frees it — where something covers it (under the main menu's screen): the
/// shader it draws with is compiled then, not in the frame the player first sees it (a dropped frame there, a few the
/// first time the game runs after an update). A class with a shader of its own gets a <c>WarmUp(parent)</c> that
/// calls <see cref="Show"/>, and a line where the level warms up.
/// </summary>
public static class ShaderWarmUp
{
    // How many drawn frames the node lives: drawn (and compiled) in the first, then freed.
    private const int Frames = 10;

    public static void Show(Node parent, CanvasItem item)
    {
        parent.AddChild(item);
        var tree = item.GetTree();
        // Frames drawn, not processed: nothing is drawn (nor compiled) while the window is minimized.
        var shownAt = Engine.GetFramesDrawn();

        void Count()
        {
            if (Engine.GetFramesDrawn() - shownAt < Frames && GodotObject.IsInstanceValid(item))
            {
                return;
            }

            tree.ProcessFrame -= Count;

            if (GodotObject.IsInstanceValid(item))
            {
                item.QueueFree();
            }
        }

        tree.ProcessFrame += Count;
    }
}
