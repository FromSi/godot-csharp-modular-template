---
name: run-godot
description: Launch the Godot project to verify a change in the running app (all UI is built in code, so behavior must be seen live). Use when asked to run/start the game or confirm a UI change actually works.
---

# Run the Godot project

Because UI is built entirely in C# (no `.tscn` for UI), a build passing is not proof
the screen looks/behaves right — run it. This skill is the quick check (does it boot, a few frames
at 1280 × 720); for screenshots of a screen at real window sizes and in both languages, driven by
a scenario with nothing left in the code, use the `qa-shots` skill (`tools/qa/shots.sh`).

**Every run gets a data folder of its own.** `user://` of a plain run is the player's real folder
(their saves and settings; on Linux `~/.local/share/godot/app_userdata/<name>/`), and a run
started from here must never read or write it: a demo that saves, resets or breaks something
would do it to the player's game. So every command below sets `XDG_DATA_HOME` to a new temporary
folder (Godot keeps `user://` under it; checked on Linux) — never drop it, also for a "harmless"
run: the game loads the settings at the start and saves when its window closes. Such a run starts
as a fresh install: no save, default settings. Only the user runs the game on their own data.

1. **Find the editor binary.** It must be the **.NET / Mono** build: check
   `which godot-mono godot godot4`, then names like `Godot_v4.*_mono*`. If none is found,
   tell the user and ask for the path — do not guess. Its version must match the
   `Godot.NET.Sdk` version in `Game.csproj` (`<godot> --version`).

2. **Build C# first** (headless-safe): `dotnet build Game.csproj`. Fix errors before launching.

3. **Run the main scene** from the repo root, in a data folder of its own:
   ```bash
   DATA=$(mktemp -d)                         # the run's own user:// lives under it
   XDG_DATA_HOME="$DATA" <godot> --path .
   ```
   Add `--headless --quit-after 2` for a smoke run (no UI, but confirms it boots).

4. **See it without a human — record frames.** Movie Maker mode renders a fixed number of
   frames to PNGs (needs a display/GPU, not `--headless`), then quits:
   ```bash
   SP=$(mktemp -d) && DATA=$(mktemp -d)      # the frames; the run's own user://
   XDG_DATA_HOME="$DATA" timeout 120 <godot> --path . --write-movie "$SP/f.png" --fixed-fps 10 --quit-after 35
   ```
   This writes `f00000000.png … f00000034.png` (frame N = N/10 s). Look at the frames that
   matter with the Read tool (it shows images), e.g. one per step of the scenario; several
   can be pasted into one grid with PIL to save reads.

   The game only shows its start screen unless something drives it. A flow whose states you want
   to see (a screen after some clicks, a dialog, both languages, real window sizes) is a scenario
   of the `qa-shots` skill — nothing to restore by hand. When it is the frames over time you need
   (an animation), add a **temporary** demo script — back the file up first and restore it with
   `command cp -f` (plain `cp` is often an interactive `cp -i` alias and would hang waiting for "y"):
   ```bash
   command cp -f src/Game/Level/GameLevel.cs "$SP/GameLevel.cs.bak"
   # at the end of GameLevel._Ready():
   #   void At(double sec, System.Action act) { GetTree().CreateTimer(sec).Timeout += act; }
   #   At(0.5, StartNewGame);
   #   At(1.5, () => Input.ParseInputEvent(new InputEventAction { Action = "ui_cancel", Pressed = true }));
   #   At(2.5, () => GD.Print("continue: ", ContinueGame()));
   dotnet build Game.csproj
   XDG_DATA_HOME="$DATA" timeout 120 <godot> --path . --write-movie "$SP/f.png" --fixed-fps 10 --quit-after 35
   command cp -f "$SP/GameLevel.cs.bak" src/Game/Level/GameLevel.cs
   git diff src/Game/Level/GameLevel.cs   # must show no demo lines
   ```
   Always restore, even if the run fails, and rebuild afterwards. To see the **Russian texts**
   (they are ~25% longer — check they fit), make the first demo line
   `GameLanguage.Apply(SettingsService.Languages[1]);` — the locale and its decimal separator
   (not saved). `GD.Print` output appears in the console next to the Movie Maker summary.

   A **failed save** or a **broken save file** is a scenario too: the recipe is in `qa-shots`
   ("A failed save, a broken save"). It makes the saves folder read-only inside the run's own data
   folder and gives the rights back in a later step. Never change the rights or the files of a
   folder outside the run's `XDG_DATA_HOME`.

5. **New `.cs` files need `.uid` files** (they are committed). A normal run creates only some;
   `XDG_DATA_HOME=$(mktemp -d) timeout 120 <godot> --headless --path . --import` generates the rest.

6. **Report** what you observed (started cleanly / errors in console / expected UI on the
   frames). If no display is available, say so and fall back to `verify` (build + tests) plus a
   note that a human should run it.

Prefer the built-in `run` skill if it already covers this project better; this skill is the Godot-specific fallback.
