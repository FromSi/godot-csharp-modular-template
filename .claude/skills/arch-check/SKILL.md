---
name: arch-check
description: Review changed C# against this template's architecture rules — layer boundaries, Game.Game namespaces, no Godot in Domain/Service/Repository, no virtual, UI built in code. Use when asked to check architecture, conventions, or review a module.
---

# Architecture check

Check the changed/target code against [CLAUDE.md](../../../CLAUDE.md) and the layer
READMEs. Report violations as a concrete list (file:line → rule → fix), not vague advice.

Checklist:

1. **Namespaces** — `Game.Game.<Module>.<Layer>`, mirroring the folder path. File name == class name.

2. **Layer boundaries** (who may know whom):
   - `Domain` — no dependencies, no Godot.
   - `Repository` — knows State only.
   - `Service` — knows Repository (interfaces from `Common`); **no Godot**.
   - `UI` — knows Service + State + `Common/UI`; Godot allowed here.
   - `Common/UI` — shared Godot widgets only, no game logic, no module types; colors shared by
     screens come from `UITheme`, not from a literal repeated in modules.
   - `Level` — knows Factories and module Services; the only place wiring happens.
   - Flag any `using Godot;` in Domain/Service/Repository and in `Level/Adapter/`.
   - **No module references another module** (`using Game.Game.<OtherModule>` inside a module).
     Cross-module data → an interface in the consumer's `Service` + an adapter in
     `Level/Adapter/`.

3. **UI in code only** — no `.tscn` for UI; the only scene is `level/game_level.tscn`. UI nodes built in C#.

4. **Dependency injection** — dependencies passed via constructors (usually through factories). Modules don't `new` each other; only `Level` wires them.

5. **No `virtual` methods** — extension via `abstract` or interface.

6. **Persistable state** — every saved POCO has a `StateSlot<T>` in `GameLevel`'s `slots` list and is
   in the `JsonConverterStateServiceTests` round trip; states are plain POCOs; no manual
   `Register(...)`, no module types in `Common` (incl. `SaveService`/`NewGameService`); repositories
   are not seeded in `GameLevel` (the slot factory does that).
   **Ids**: every entity (item inside a state) has an `int Id`, slot states themselves don't; references are an id + display snapshot, not nested
   objects of another state; checks look up by id and compare the snapshot; `Id` isn't reused as
   a player-visible number.

   **Saving**: game saves only via `GameLevel.SaveGame()` (its `bool` result reaches the player);
   no `SaveService.Save()` in module code; data that survives New Game has its own `SaveService`.

   **The save's format** (it outlives the code): every saved property has a public setter (a
   collection is `{ get; set; } = []`); no slot moved or removed, no state class, saved property or
   member of a saved enum renamed or removed without a new `SavePath` version or code reading the
   old form; a new saved state is in `SaveCompatibilityTests.Slots` and has a filled sample in
   `SaveWarmUp`; `tests/Game.Tests/Level/Saves/` — no golden file edited, `enum_names.txt` only
   added to. A loaded state is not trusted to match today's constants (an item is found by a
   search, not by an index a constant promises).

7. **Session lifetime** — no Load / New Game while a game UI exists; game UIs live in the
   screen built by `GameLevel.EnterGame()`, subscribe in `_Ready`, unsubscribe in `_ExitTree`.
   No `DateTime.Now` / `new Random()` in Service (use `IClockService` / `IRandomGeneratorService`).

8. **Tests** — engine-free `Service`/`Domain`/`Level` classes have tests; `Common` deps are mocked;
   mutable test fields are assigned in `[SetUp]`, not inline. A number kept in step by hand (a sum,
   a number repeated in a text) has a test that recomputes it from its source.

9. **One place for one thing** — a question about a state asked by two services is one static
   method, not a private copy in each; a refusal's reason and its check are one method (`Why…()`
   returns the reason, `Can… => no reason`; the reason's test runs on the real rule, not on a mocked
   "can"); a decision that needs no Godot (a bar's fraction, seconds left, a chance, what can be
   picked) is in `Service` / `Domain` with a test, not in `UI`. Search for an existing helper
   before accepting a new one.

10. **The first show** — nothing heavy when the player first sees a thing: a texture goes through
   `ArtLoader` and is requested while the menu is up; a widget with a shader of its own has a
   `WarmUp(parent)` over `ShaderWarmUp.Show`, called in `GameLevel._Ready` by the game that draws
   it; a new window was timed by the `perf` scenario against `tools/qa/perf-baseline.md` (the
   `qa-shots` skill, "Timing"). Per frame nothing is rebuilt that did not change.

11. **Texts** (see "Texts and translation" in [src/Game/README.md](../../../src/Game/README.md)) —
   every player-facing text is English in code and has an entry in `locale/ru.po` (and every other
   `locale/*.po`); a text with values goes through `Localize.Format` with a whole-sentence template,
   no `$"..."` / `+` / `string.Format` / `string.Join` building what the player sees from words (only a
   template without words — `"{0}: {1}"` — may join texts that are already translated, and it is no
   msgid); a word that changes its form in Russian (case, gender, plural) goes in as its own form's
   msgid or a whole template per value, never its base name glued in; a `Domain`/`Service` text with values
   is a `GameText` (never a sentence built there, never kept in a saved state); decimal numbers go
   through `Localize` (`Format` with a `double`, or `Number`; no `ToString()` / `Replace('.', ',')`);
   `Domain`/`Service` return English and
   never translate (no `TranslationServer` / `Tr` / `Localize` outside `UI` and `Level` screens); a
   text drawn (`DrawString`) or measured (`GetStringSize`) is translated first; a label showing what the
   player typed has `AutoTranslateMode = Disabled`; Russian speaks to the player as «ты», never «вы»;
   no glyph the font lacks (`★`, `→`, `▼`, `►` — draw it, `Common/UI/StarMark`); prose for the
   player (hints, tutorial steps, refusal reasons) is plain in English and in Russian — only words,
   commas and periods, no dashes, colons, quotes, arrows, `+` / `=` / `×`, formulas or needless
   numbers, ordinals in words — and is listed in `TranslationTests.Prose()` (compact stat lines like
   "+4/s" keep their own style); data
   texts shown as is are in `TranslationTests.EveryDataTextIsTranslated`; nothing generated from
   untranslated words; no tautology within a text or between texts shown together; every
   `LineEdit` / `TextEdit` has `ContextMenuEnabled = false` (its menu is Godot's English) unless
   its menu texts are in `ru.po`. Exceptions: a
   language's own name (never in `ru.po`), texts without words (`1920 × 1080 (16:9)`, may use
   `$"..."`), logs (English).

12. **Style** — 4 spaces (no tabs), ≤120 chars, no trailing whitespace, braces on all blocks
   (except short `?:`), ≤3 nesting levels, `using` order project (`Game.*`) → BCL (`System.*`) →
   third-party (`Godot`, `Moq`, `NUnit`). The `verify` skill has the line-length/whitespace commands.

If everything passes, say so briefly. Otherwise list each violation with the fix.
