---
name: qa-shots
description: Take screenshots of the running game at real window sizes by a scripted scenario (menu, settings, game screen, any state) and time it (a frame, each first time), without touching the player's data or leaving code behind. Use after any visible UI change, to check a screen in both languages, to refresh the README screenshot, to measure what a change costs, or to write a golden save file.
---

# QA screenshots

`tools/qa/shots.sh` runs the game by a scenario and saves PNGs of the window at the sizes asked
for. Use it for **any change the player can see**: a build and green tests say nothing about how a
screen looks. `run-godot` stays for quick checks (does it boot, a few frames at 1280 × 720).

```bash
tools/qa/shots.sh smoke                                  # the sample: 1920x1080 and 3200x1800, English
QA_LANGS="en ru" tools/qa/shots.sh smoke "1920x1080"     # both languages, one size
QA_OUT=<folder> tools/qa/shots.sh <path>/my.cs.txt       # your scenario, your folder
```

- `<scenario>` — a name from `tools/qa/scenarios/` or a path to a `*.cs.txt` file (keep a
  one-off scenario in your temporary folder, not in the repo).
- Sizes — default `"1920x1080 3200x1800"`: Full HD and a big screen, where the 1280 × 720 layout
  is stretched 1.5× and 2.5×. A window bigger than the screen may be cut by the window manager —
  the file name carries the size the picture really has.
- `QA_LANGS` — the languages' codes (default `en`); check Russian too: its texts are longer.
- `QA_OUT` — where the PNGs go (default a new temporary folder, printed at the end): files
  `<scenario>-<language>-<size>-<name>.png`. The folder is temporary — a picture worth keeping is
  copied where it belongs (the README's ones — by `tools/qa/readme.sh`, see below).
- `QA_CROP` — `"1120x630"`: only the middle of each picture is kept, that many window pixels (a
  small picture of a centered screen, as in the README); without it the whole window.
- `GODOT` — the .NET build of the editor, if it is not `godot-mono` / `godot` / `godot4`.

**Before a run write the user one line saying what it is for** — a game window opens on their
screen for a few seconds per size and language. **Then look at the pictures** (the Read tool shows
images; several can be pasted into one sheet with PIL): a shot that exists proves nothing, a shot
looked at does. Say what you saw.

## README screenshots

`screenshots/*.png` are the pictures in the README's table. **Before a commit with a change the
player can see on one of those screens, refresh them and look at them:**

```bash
tools/qa/readme.sh        # plays scenarios/readme.cs.txt in English and Russian, rewrites screenshots/
```

- The pictures are small on purpose: a 1920x1080 window, the middle 1120x630 kept (`QA_CROP`). The
  screens are centered, and a whole frame would be unreadable at the width the README shows it.
- Six pictures, two columns: the menu, the game screen, the settings, the failed-save question,
  the language list and the game screen in Russian. Which language's picture of which shot is
  kept is the `keep <language> <shot> <file>` list at the bottom of `readme.sh`.
- A new screen worth showing: a `Shoot` in [readme.cs.txt](../../../tools/qa/scenarios/readme.cs.txt),
  a `keep` line in `readme.sh`, a cell in the README's table with a caption of about five words.
  Keep the table to what tells a newcomer what the game is at a glance — six pictures at most.
- The pictures change on every run (the game screen shows the time of the change), so commit
  them only together with a visible change.
- The scenario's failed save needs Unix file modes (Linux, macOS), as in the recipe below.

## How it works

- `GameLevel` declares `partial void RunQaScenario();` and calls it at the end of `_Ready()`. With no
  implementation the compiler drops the call — the game has no QA code.
- The script copies the helpers ([tools/qa/GameLevelQa.cs.txt](../../../tools/qa/GameLevelQa.cs.txt))
  and the scenario to `src/Game/Level/GameLevelQa*.cs` (git-ignored), builds, runs the game once per
  size and language, and **always** — also after a build error, a crash or Ctrl+C — deletes those
  files, builds again and prints `QA clean-up: ok` (no QA files in `src`, `git status` of `src` as
  before). A scenario that does not compile is reported and the game is not run.
- Every run has its own data folder (`XDG_DATA_HOME` under `QA_OUT/.data/`): saves and settings of
  the player are never read or written; the helpers refuse to run without it. So each run starts
  as a fresh install: no save (Continue inactive), default settings.
- Only the scenario's lines (`QA: …`) and errors are printed.

## Writing a scenario

A file with the second half of `GameLevel` — start from
[tools/qa/scenarios/smoke.cs.txt](../../../tools/qa/scenarios/smoke.cs.txt):

```csharp
using Godot;

namespace Game.Game.Level;

public partial class GameLevel
{
    partial void RunQaScenario()
    {
        Shoot(0.5, "menu");                                   // 0.5 s after the start
        Do(0.2, () => Click(Find<Button>("Settings")));       // 0.2 s after the previous step
        Shoot(0.4, "settings");
        Do(0.2, () => Press("ui_cancel"));                    // Esc
        Do(0.2, () => Log($"closed: {FindAll<Settings.UI.SettingsUI>().Count == 0}"));
        Quit(0.3);                                            // always the last step
    }
}
```

| Helper | What it does |
|--------|--------------|
| `Do(after, action)` | a step `after` seconds past the previous one; an exception in it is printed (`QA: step failed: …`), the run goes on |
| `Shoot(after, name)` | a picture of the window once the frame is drawn; the PNG is written on a worker thread |
| `Click(control)` / `Click(position, button)` | a mouse press and release; `Mouse(position)` only moves the pointer (hover, a tooltip) |
| `Press(action)` | an input action pressed and released: `"ui_cancel"` (Esc), `"ui_accept"` (Enter) |
| `Find<T>(text)` / `FindAll<T>()` | visible controls of a type; `Find` throws when there is none. A plain control text is found by its English msgid in any language |
| `Log(text)` | a line in the output — print what a step checked (`Log($"continue is off: {button.Disabled}")`) |
| `Quit(after)` | waits for the PNGs and closes the game; without it the run ends by the timeout (`QA_TIMEOUT`, 120 s) |

- It is code inside `GameLevel`: its private fields and methods are at hand (`CurrentLevel`,
  `StartNewGame()`, a service). Name `Godot.Color` and `global::Game.Game.…` in full where a name
  is ambiguous there.
- Give a change a moment before a shot (0.3–0.5 s): a screen is built, a drop-down opens.
- A drop-down: `FindAll<OptionButton>()[0].ShowPopup()`, then `.GetPopup().Hide()`.

## A failed save, a broken save

A save fails when its folder can't be written: the scenario takes the write right away from
`user://saves` and gives it back in a later step. The folder is the run's own (`XDG_DATA_HOME`,
see above) — the player's saves are not involved, and this is the only place to do it: never
`chmod` a folder of the real data. Unix file modes: **Linux and macOS only**. The whole scenario
(any game built on the template: it uses the menu and Esc only):

```csharp
using System;
using System.IO;
using Godot;

namespace Game.Game.Level;

public partial class GameLevel
{
    partial void RunQaScenario()
    {
        Do(0.5, () => Click(Find<Button>("New Game")));
        Do(0.4, () => QaLockSaves(true));
        Do(0.2, () => Press("ui_cancel"));                        // Esc: the save fails, the game asks
        Shoot(0.4, "failed-save");
        Do(0.2, () => Log($"the save failed: {IsLastSaveFailed}"));
        Do(0.1, () => Log($"still in the game: {CurrentLevel == Enum.Level.Main}"));
        Do(0.1, () => QaLockSaves(false));                        // the rights back, a step later
        Do(0.2, () => Log($"the save works again: {SaveGame()}"));
        Quit(0.3);
    }

    // The saves folder read-only (every save fails) or writable again. The check keeps the build free of the
    // CA1416 warning ("not supported on Windows").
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
```

- Always give the rights back in the scenario, so the temporary folder can be deleted afterwards.
  If a run dies before that step, `shots.sh` still makes the run's data folder writable again
  when the game exits.
- A **broken save file**: write garbage to it in a step, then press Continue —
  `File.WriteAllText(ProjectSettings.GlobalizePath(SavePath), "{ broken")` (`SavePath` is
  `GameLevel`'s; the folder exists after the first good save).

## Timing

[tools/qa/scenarios/perf.cs.txt](../../../tools/qa/scenarios/perf.cs.txt) measures what a frame costs and what
every "first time" costs: New Game, a cold and a warm Continue, the first and the next saves, the return to the
menu. Vsync is off, so a frame's time is its real cost. Two runs into one folder — the second finds the save of
the first and continues it cold:

```bash
QA_OUT=<folder> tools/qa/shots.sh perf "1920x1080"      # no save yet: New Game
QA_OUT=<folder> tools/qa/shots.sh perf "1920x1080"      # the first run's save: a cold Continue
```

- `QA: call | <what> | <ms>` is the call's own time on the main thread; `QA: phase | <what> | … max …` the frames
  after it — a phase's max frame holds the call and what it left to the first draw. `Timed(after, name, action)`
  and `Phase(after, name)` are the scenario's own helpers.
- **Compare with [tools/qa/perf-baseline.md](../../../tools/qa/perf-baseline.md)**: the same scenario before and
  after the change, on the same machine. A change that adds a window, a shader, a texture or a saved state is
  measured; the baseline is rewritten with the new numbers when they are meant to stay.
- **One run is noisy**: a first time may come out twice as long once in a few runs. Measure a cold entry three
  times (three fresh folders) and compare what repeats.
- A new window of the game gets a `Timed` / `Phase` pair there for its first opening and its second.
- The first times are cut by the warm-ups under the menu (`CodeWarmUp`, `SaveWarmUp`, `ShaderWarmUp`,
  `ArtLoader`) — the table at the end of the baseline says which cost has which cure.

## A golden save file

`tests/Game.Tests/Level/Saves/` holds files written by the game; `SaveCompatibilityTests` load them with the
real types, so a change that breaks the saves players have fails there. A new file (a format changed on purpose,
a new saved state) is written by a scenario — never by hand, and an old file is never edited. The state is set
and the file saved and copied out **in one step**: between steps the game goes on changing its states.

```csharp
using Game.Game.Common.Service;
using Game.Game.Settings.Domain;
using Game.Game.Settings.Enum;
using System.IO;
using Godot;

namespace Game.Game.Level;

public partial class GameLevel
{
    partial void RunQaScenario()
    {
        Do(0.5, () =>
        {
            // Every slot filled: no default value, no empty list, no null — and every enum member worth pinning.
            _idRepository.GetOne().Counter = 42;
            _noteService.SetText("Note 2048, заметка");           // the example's state: your game's states here
            Log($"game saved: {_saveService.Save()}");

            var settings = _settingsRepository.GetOne();          // set by the properties: the window stays as it is
            settings.DisplayMode = DisplayMode.Fullscreen;
            settings.WindowWidth = 1600;
            settings.WindowHeight = 900;
            settings.LanguageCode = "ru";
            var slot = new StateSlot<SettingsState>(_settingsRepository, () => new SettingsState());
            Log($"settings saved: {new SaveService(SettingsPath, _fileHandlerService, [slot]).Save()}");

            var folder = System.Environment.GetEnvironmentVariable("QA_OUT")!;
            File.Copy(ProjectSettings.GlobalizePath(SavePath), Path.Combine(folder, "game.save"), true);
            File.Copy(ProjectSettings.GlobalizePath(SettingsPath), Path.Combine(folder, "settings.json"), true);
        });
        Quit(0.3);
    }
}
```

Run it once (`QA_OUT=<folder> tools/qa/shots.sh <file> "1920x1080"`), read the two files (a debug build writes
plain JSON), copy the one you need into `tests/Game.Tests/Level/Saves/` and assert its values in
`SaveCompatibilityTests`. A file of an old form can only be written by the old code: write it **before** the
change that alters the form.

## What reaches the controls

Checked on Godot 4.7 (Linux, X11), with the window focused and with the focus held by another
program's window — the same in both:

- **mouse**: `GetViewport().PushInput(event, true)` (what `Click` / `Mouse` do; positions are the
  ones of `Control.GetGlobalRect()`) presses buttons, closes a `ClickCatcher`, hovers.
  `Input.ParseInputEvent` works for the mouse too, but takes window pixels
  (`GetViewport().GetFinalTransform() * position`);
- **actions and keys**: `Input.ParseInputEvent(new InputEventAction { … })` (what `Press` does) and
  an `InputEventKey` the same way reach `_Input` / `_UnhandledInput` and the hotkeys (F11);
  `GetViewport().PushInput` with an action works as well;
- **don't** turn `GuiEmbedSubwindows` off in a scenario: with native sub-windows the pushed mouse
  events no longer reach the controls;
- the user's real pointer moving over the window during a run can change what is hovered.
