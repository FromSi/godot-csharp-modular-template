// The README's screenshots (tools/qa/readme.sh runs it and copies the pictures to screenshots/): the game screen
// with a saved value, the question a failed save asks, the menu with a save to continue, the settings and their
// list of languages. Each run plays all of them in one language; readme.sh picks which language's picture of
// which screen the README shows. The failed save takes the write right from the run's own saves folder (Unix file
// modes: Linux and macOS) and gives it back two steps later.
using System;
using System.IO;
using System.Linq;
using Godot;

namespace Game.Game.Level;

public partial class GameLevel
{
    partial void RunQaScenario()
    {
        Do(0.5, () => Click(Find<Button>("New Game")));

        // What the game screen shows at its best — the two steps to rewrite for your game.
        Do(0.4, () => Find<LineEdit>().Text = "2048");
        Do(0.2, () => Click(Find<Button>("Save")));

        Do(0.1, () => Mouse(Vector2.Zero));
        Shoot(0.4, "game");

        Do(0.2, () => QaLockSaves(true));
        Do(0.2, () => Press("ui_cancel"));
        Shoot(0.4, "failed-save");
        Do(0.2, () => Press("ui_cancel"));
        Do(0.2, () => QaLockSaves(false));

        Do(0.2, () => Press("ui_cancel"));
        Shoot(0.5, "menu");
        Do(0.1, () => Log($"back in the menu with a save: {CurrentLevel == Enum.Level.MainMenu}"));

        Do(0.2, () => Click(Find<Button>("Settings")));
        Do(0.1, () => Mouse(Vector2.Zero));
        Shoot(0.4, "settings");
        Do(0.2, () => FindAll<OptionButton>().Last().ShowPopup());
        Shoot(0.4, "languages");
        Do(0.2, () => FindAll<OptionButton>().Last().GetPopup().Hide());
        Do(0.2, () => Press("ui_cancel"));

        Quit(0.3);
    }

    // The saves folder read-only (every save fails) or writable again; see the qa-shots skill.
    private static void QaLockSaves(bool isLocked)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("a read-only folder needs Unix file modes");
        }

        var folder = ProjectSettings.GlobalizePath("user://saves");
        var readOnly = UnixFileMode.UserRead | UnixFileMode.UserExecute;

        Directory.CreateDirectory(folder);
        File.SetUnixFileMode(folder, isLocked ? readOnly : readOnly | UnixFileMode.UserWrite);
    }
}
