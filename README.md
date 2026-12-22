# Godot C# Modular Template

A starter for **Godot 4.7 + C# (.NET 8)** projects with a clean modular architecture.
Everything (engine, `.csproj`, solution, tests, formatting, `Nullable`) is already
set up — clone it, rename it, and start writing your own module instead of wrestling
with plumbing.

## Why use it

- 🚀 **Zero setup.** Engine, solution, tests, `Nullable` — preconfigured. Clone and build a feature.
- 🧩 **Modular.** One folder per feature; add or remove without touching the rest.
- 🧠 **Engine-free logic.** `Domain`/`Service` don't know Godot — test them without the editor.
- 🎛️ **UI as code.** Built in C#, not `.tscn` — clean git diffs and real code review.
- 💾 **Save system ready.** Main menu (Continue / New Game) + JSON saves written safely via a temp file (a save cut off mid-replace is still loaded), with a warning when a save fails; a new saved state is one line. Golden save files and a list of saved enum names fail a test when a change would break the saves players have.
- 🖥️ **Settings.** Windowed / fullscreen (F11, Alt+Enter), window resolution and language, kept in their own file.
- 🌍 **Localization.** English by default, Russian built in: texts are English in code, translated via `locale/ru.po` and switched at once in Settings (numbers take the language's decimal separator); tests catch an empty, duplicate or broken entry, a missing data text, a formal «вы» and prose that is not plain.
- 🎨 **One look, one file.** Menu, settings and dialogs share a flat theme; colors and every frame come from `UITheme` — [change that file](src/Game/Common/README.md#the-look--uitheme) and the whole game follows.
- 🧱 **Shared widgets.** Modal windows and a confirm dialog, themed buttons, a counter badge, sprite sheets, popup placement, a font-fitting label, floating texts, a GPU outline round any picture, a blurred backdrop, a HiDPI nine-patch, step progress, a "press here" pulse, a background texture loader — [the list](src/Game/Common/README.md#ui--shared-widgets-ui).
- ⚡ **No stutter on a first time.** The game's code, the save's JSON and a widget's shader warm up under the menu, so entering the game and the first save cost no dropped frame.
- 📸 **QA screenshots and timing.** `tools/qa/shots.sh` plays a scenario and saves the screens at real window sizes and in each language, with the player's data untouched and no code left behind; the `perf` scenario times a frame and every first time against [a baseline](tools/qa/perf-baseline.md); `tools/qa/readme.sh` refreshes the pictures below the same way.
- 🤖 **Built for AI agents.** `CLAUDE.md` + [skills](.claude/skills) so features land the same way every time.

<table>
  <tr>
    <td align="center"><img src="screenshots/menu.png" width="420" alt="The main menu"><br>Main menu with a save to continue</td>
    <td align="center"><img src="screenshots/game.png" width="420" alt="The example screen"><br>Example screen: state, observer, save</td>
  </tr>
  <tr>
    <td align="center"><img src="screenshots/settings.png" width="420" alt="The settings window"><br>Settings: window, resolution, language</td>
    <td align="center"><img src="screenshots/failed-save.png" width="420" alt="The question after a failed save"><br>A failed save asks before leaving</td>
  </tr>
  <tr>
    <td align="center"><img src="screenshots/languages-ru.png" width="420" alt="The language list in Russian"><br>Russian picked in the settings</td>
    <td align="center"><img src="screenshots/game-ru.png" width="420" alt="The example screen in Russian"><br>The same screen in Russian</td>
  </tr>
</table>

The pictures are taken from the running game by `tools/qa/readme.sh` — one command refreshes them all.

## Stack
- Godot 4.7 (Mono / .NET)
- C# (.NET 8.0; Android builds target .NET 9.0)
- Nullable reference types enabled (`<Nullable>enable</Nullable>`)
- NUnit + Moq for tests (in [tests/Game.Tests](tests/Game.Tests))

## Running
1. Open `project.godot` in Godot 4.7 (the .NET build of the editor).
2. The editor imports assets and builds the C# on its own.
3. F5 — launches the main scene [level/game_level.tscn](level/game_level.tscn):
   the main menu (**Continue / New Game / Settings / Quit**). New Game opens the example screen — an
   input field and **Random / Save / Menu** buttons; Esc saves and returns to the menu. Settings →
   Language switches English / Русский.

Build/test from the console:
```bash
dotnet build Game.csproj      # build the game code
dotnet test Game.sln          # run the tests
```

## Architecture at a glance

The game is assembled from independent **feature modules** on a shared foundation,
and everything is wired in one place:

```
Level ─────► Modules ─────► Common
(assembles)  (use them)     (knows nobody)
```

- **Common** — reusable infrastructure (storage, ids, randomness, files, JSON, translation, shared widgets).
- **Modules** (e.g. `Example`) — separate features, one folder each, with the layers
  `Domain / Service / UI / UI/Factory`.
- **Level** — the composition root: [GameLevel](src/Game/Level/GameLevel.cs) wires up
  services and screens by hand, and switching goes through observers (`ILevelObserver`).
  Modules exchange data only through interfaces that `Level` adapts.

## Documentation

Details live in READMEs next to the code:

- [src/Game/README.md](src/Game/README.md) — architecture overview, conventions, how
  to add a new feature. **Start here.**
- [src/Game/Common/README.md](src/Game/Common/README.md) — the infrastructure (foundation).
- [src/Game/Level/README.md](src/Game/Level/README.md) — game assembly and screen switching.
- [src/Game/Example/README.md](src/Game/Example/README.md) — the sample feature module.
- [src/Game/MainMenu/README.md](src/Game/MainMenu/README.md) — the start menu.
- [src/Game/Settings/README.md](src/Game/Settings/README.md) — player settings.

## Tests
Tests are in [tests/Game.Tests](tests/Game.Tests), a separate project referencing
`Game.csproj`. Example with mocks (Moq) of the file handler and the random generator:
[NoteServiceTests](tests/Game.Tests/Example/Service/NoteServiceTests.cs).
