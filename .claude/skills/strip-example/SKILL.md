---
name: strip-example
description: Cleanly remove the Example demo module and its wiring, tests and docs, turning the template into a bare project. Use when the template is becoming a real game and the demo is no longer needed.
---

# Strip the Example module

The `Example` module is a demo; removing it must leave the project building and running
(menu → New Game → game screen → Esc → menu). Confirm with the user before deleting.
`Common` (with `GameText`, `ObserverList`, `UITheme`, `ConfirmDialog` and the other widgets of `Common/UI` — the
example only uses them), `MainMenu`,
`Settings`, `QuitLevel`, `MainMenuLevel`, `Level/Adapter/SettingsFileStore`, the slot-based save system and the
shared test helpers (`tests/Game.Tests/Common/`, `SeededRandom` included) stay.

Steps:

1. **Delete the module and its tests** — `src/Game/Example/` (with `.uid` files and its README)
   and `tests/Game.Tests/Example/`.

2. **Replace the game screen.** `src/Game/Level/ExampleLevel.cs` hosts the Example UI and is
   what `GameLevel.EnterGame()` builds. Ask the user which they want:
   - the screen of their first real module (use `add-module` + `add-screen`), or
   - a minimal placeholder `src/Game/Level/GameScreenLevel.cs`: a `Control, ILevelObserver`
     with a centered `Label`, `Visible = newLevel == Enum.Level.Main`, Esc → `ReturnToMenu()` in
     `_Input` (keep `GetViewport().SetInputAsHandled()`), `ShowSaveResult(bool)` and the
     "Recent progress will be lost." dialog (Leave / Stay, a `ConfirmDialog`) — copy those three from
     `ExampleLevel` before deleting it.
     `ExampleLevel.ShowSaveResult` only passes the result to `ExampleUI`; the placeholder shows it
     itself, as `ExampleUI.ShowSaveResult` did: "Saved" / "Could not save the game" on the label, the
     failure in `UITheme.Error`. The shared look came from `ExampleUI` too: the placeholder sets
     `Theme = UITheme.Create()` and puts a full-rect `ColorRect { Color = UITheme.Background }` under
     its label, so the game screen matches the menu.
   Delete `ExampleLevel.cs` and change the `_gameScreen` field type / `EnterGame()` accordingly.

3. **Unwire from [GameLevel](../../../src/Game/Level/GameLevel.cs)**:
   - remove the `using Game.Game.Example.*;` lines;
   - remove the `NoteState` repository, `NoteService`, `ExampleUIFactory` fields and their construction;
   - remove `new StateSlot<NoteState>(...)` from the `slots` list (nothing else in `Common` refers
     to `NoteState` — `SaveService`/`NewGameService` work on slots only).

4. **Fix the JSON round-trip test**
   [JsonConverterStateServiceTests](../../../tests/Game.Tests/Common/Service/JsonConverterStateServiceTests.cs):
   drop `NoteState` from the `Register` list and from the round trip (keep `IdState` and
   `SettingsState`); in `Serialize_SkipsUnregisteredTypes` and `BrokenJson_ReadsAsNoStates` use
   `SettingsState` instead of `NoteState`.

   The save's format and warm-up name `NoteState` too:
   - [SaveWarmUp](../../../src/Game/Level/SaveWarmUp.cs): remove the `NoteState` sample and the
     `using Game.Game.Example.Domain;` line;
   - [SaveCompatibilityTests](../../../tests/Game.Tests/Level/SaveCompatibilityTests.cs): remove
     `typeof(NoteState)` from `Slots`, the `using` line and the note's asserts in
     `ASaveOfTheGame_LoadsAsItWasWritten`;
   - `tests/Game.Tests/Level/Saves/game.save` holds a `NoteState` no slot reads any more:
     `ACurrentFile_WrittenAgain_IsTheSame("game.save")` fails — expected, the file's form changed. No released
     build wrote it, so **replace** it: write a new one with the game ("A golden save file" in the `qa-shots`
     skill; drop the `_noteService` line of that recipe, here and in the skill) and copy it over the old one.
     `settings.json`, `settings_numbers.json` and `enum_names.txt` stay.

5. **Texts** — drop the `# Example` section of [locale/ru.po](../../../locale/ru.po) (the texts only
   `ExampleUI` showed), but keep what the new game screen still shows: the
   `# Game screen: leaving after a failed save` section with the "Recent progress will be lost."
   dialog (Leave / Stay), "Could not save the game" (its title; the menu uses it too) and the
   `# Common: shared widgets` section ("Close"). Move `Saved` from the `# Example` section to
   the game screen's one if it copies `ShowSaveResult`, and add the placeholder `Label`'s text (or
   the new module's texts) — nothing checks that a text in code is in `ru.po`.
   In [TranslationTests](../../../tests/Game.Tests/Locale/TranslationTests.cs) remove the example's
   hint ("Random number generated. Press Save to store it.") from `Prose()` — it is checked against
   `ru.po` and fails once the `# Example` section is gone; the two failed-save texts stay there.

6. **Docs** — remove/replace mentions of `Example`, `NoteState`, `NoteService`, `ExampleUI`,
   `ExampleLevel` in root [README.md](../../../README.md) (incl. the screenshots' captions),
   [CLAUDE.md](../../../CLAUDE.md) (the namespace example), [src/Game/README.md](../../../src/Game/README.md),
   [Common/README.md](../../../src/Game/Common/README.md) (ClockService and Observer live examples) and
   [Level/README.md](../../../src/Game/Level/README.md) (game screen, control flow). The README's
   pictures `screenshots/game.png` and `game-ru.png` show the example screen, and
   `tools/qa/scenarios/readme.cs.txt` fills its field and presses its Save (the two steps marked
   there): rewrite those steps for the new game screen (or drop them), run `tools/qa/readme.sh`,
   look at the pictures and fix the captions in the README's table.

7. **Update links in the skills.** The skills describe patterns with inline snippets, but some
   still name Example files as optional references. Find them:
   ```bash
   grep -rnE 'Example|NoteState|NoteService|ExampleUI|ExampleLevel' .claude/skills CLAUDE.md README.md src tests locale
   ```
   Point each hit at the replacement module/screen, or drop the reference — no link may lead
   to a deleted file. (This skill itself may keep its own mentions.)

8. Run the `verify` skill (0 warnings, green tests, clean style checks), then
   `tools/qa/shots.sh smoke` (the `qa-shots` skill; the sample scenario uses no Example type) to
   confirm menu → settings → New Game → game screen → Esc → menu, and look at its pictures.
