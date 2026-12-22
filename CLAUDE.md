# CLAUDE.md

Guidance for AI agents working in this repo. Read the layer READMEs before changing
architecture: [src/Game/README.md](src/Game/README.md) (start here),
[Common](src/Game/Common/README.md), [Level](src/Game/Level/README.md),
[Example](src/Game/Example/README.md).

## What this is
A **Godot 4.7 + C# (.NET 8)** modular game template. Game code is `Game.csproj`
(assembly `Game`); tests are a separate project `tests/Game.Tests`.

## Commands
```bash
dotnet build Game.csproj      # build game code
dotnet test Game.sln          # run all tests
```
- Android builds target **.NET 9.0** (conditional `TargetFramework` in Game.csproj); everything else is .NET 8.0.
- `<Nullable>enable</Nullable>` is on — keep it building with **0 warnings**.
- `tests/**` is excluded from `Game.csproj` compilation (`DefaultItemExcludes`); the tests are a separate project.

## Architecture in one line
`Level` (composition root) → feature `Modules` → `Common` (infrastructure).
Dependencies point only toward `Common`; `Common` knows nothing about modules or `Level`.
Details and the "add a feature" steps are in [src/Game/README.md](src/Game/README.md) — don't duplicate them elsewhere.

## Layout
- `src/Game/Common/` — reusable infrastructure (no game logic here); `Common/UI/` holds the shared look (`UITheme` — the one file a game changes for its own look), shared Godot widgets (`UIButtons`, `UIModal`, `ConfirmDialog`, `SpriteSheet`, `FitLabel`, `FloatingText`, `Outline`, … — the table in [Common/README.md](src/Game/Common/README.md)) and `Localize`.
- `src/Game/<Feature>/` — one folder per feature, layers `Domain / Service / UI / UI/Factory` (+ `Enum/`, `Observer/` when needed).
- `src/Game/MainMenu/` — start menu UI (Continue / New Game / Settings / Quit).
- `src/Game/Settings/` — player settings (windowed / fullscreen, resolution, language), saved to their own file.
- `src/Game/Level/` — composition root (`GameLevel`), level screens, cross-module adapters (`Level/Adapter/`); the only place wiring happens.
- `level/game_level.tscn` — the single Godot scene (main scene).
- `locale/ru.po` — the Russian translation (msgid = the English text in code); registered in `project.godot`.
- `tests/Game.Tests/` — NUnit + Moq, mirrors the `src/Game` folder structure; `Locale/` checks the translations; `Level/Saves/` holds save files written by the game, loaded by `SaveCompatibilityTests` and never edited.
- `tools/qa/` — screenshots and timing of the running game by a scenario (`shots.sh`, the `qa-shots` skill): `scenarios/smoke.cs.txt` (a walk over the screens), `perf.cs.txt` (what a frame and each first time cost), `perf-baseline.md` (the last measured numbers); `readme.sh` refreshes the README's pictures; `tools/` is not imported by Godot (`.gdignore`) and not compiled.
- `screenshots/` — the README's pictures (the menu, the game screen, the settings, a failed save, two in Russian), written only by `tools/qa/readme.sh`; not imported by Godot (`.gdignore`).

## Naming
- **Namespaces mirror the folder path with a `Game.Game` prefix**: `src/Game/Example/Service` → `namespace Game.Game.Example.Service`. (The double `Game` = assembly `Game` + `src/Game`.) This is the most common gotcha — match it exactly.
- Classes/files/methods/public props: `PascalCase`. File name == class name.
- Private fields: `_camelCase`. Locals/params: `camelCase`. Names full and descriptive.

## Layer rules
| Layer                          | Knows about                     | Tested |
|--------------------------------|---------------------------------|--------|
| `<Module>/Enum`                | —                               | —      |
| `<Module>/Domain`              | —                               | +      |
| `<Module>/Repository`          | State                           | +      |
| `<Module>/Service`             | Repository                      | +      |
| `<Module>/UI`                  | Service, State, `Common/UI`     | —      |
| `Common/UI`                    | Godot (shared widgets)          | —      |
| `Level` screens                | Factory                         | —      |
| `Level/Adapter`                | module Services (no Godot)      | +      |

## Hard constraints
- **C# only.** All logic, UI and models in C#. No GDScript.
- **No `.tscn` for UI.** Build every UI node in code. The only scene is `level/game_level.tscn`.
- **Godot API only in `UI` (module or `Common/UI`) and `Level` screens.** `Domain`/`Service`/`Repository` must stay engine-free (that's why they're testable).
- **Dependency injection via constructors**, usually through factories. `Level` creates and wires everything; modules never create each other.
- **Modules never reference each other.** Cross-module data: the consumer declares an interface in its own `Service` (e.g. `I<Consumer>Catalog`), an adapter in `src/Game/Level/Adapter/` implements it over the other module's service. See [Level/README.md](src/Game/Level/README.md).
- **State = POCO.** To persist a state: add one `StateSlot<T>(repository, createFresh)` to the `slots` list in [GameLevel](src/Game/Level/GameLevel.cs) — that saves, loads, resets it on New Game and registers its type for JSON. [SaveService](src/Game/Common/Service/SaveService.cs) / [NewGameService](src/Game/Common/Service/NewGameService.cs) work on slots only and never reference module types; module services do no file I/O. Repositories start empty and are filled by `NewGameService.Create()`. Add the state to `JsonConverterStateServiceTests` (real JSON round trip) and a filled sample to `SaveWarmUp`. Data that must survive New Game (settings) gets its own `SaveService` + path instead of a game slot. See the `add-persistable-state` skill.
- **Saves can fail, and never throw.** `SaveService.Save()` / `GameLevel.SaveGame()` return `bool` (the file is written to `.tmp`, read back, then renamed — the old save is never damaged; a load without a good main file reads the finished `.tmp` and moves it into place: a rename on Windows is not one step). Everything under `SaveService.Save()` turns an error into `false` + `LastFailure`, an exception included. Every game save goes through `GameLevel.SaveGame()`, which logs and shows the failure; leaving the game after a failed save asks before losing progress.
- **Saves outlive the code.** A player's file is read by every later build, so without a new `SavePath` version or a migration never: reorder or remove a slot, rename a state's class or a saved property, rename or remove a member of a saved enum (enums are written by name — adding a member anywhere is fine; numbers of old files are still read). A saved property has a setter: a get-only (computed) one is not written. [SaveCompatibilityTests](tests/Game.Tests/Level/SaveCompatibilityTests.cs) load files written by earlier builds (`tests/Game.Tests/Level/Saves/`) and stay green: a format changed on purpose adds a new file there, an old one is never edited; `enum_names.txt` there lists every member of every saved enum — lines are only added.
- **A loaded state need not match today's constants.** A save made when a limit was 6 still holds 6 items: when such a constant changes, repair the state after the load (not at its uses), and reach an item by a search, not by an index a constant promises.
- **A refusal's reason and its check are one method.** `Why…()` returns the reason, `Can… => no reason`; a reason's test runs on the real rule, not on a mocked "can".
- **One question, one place.** A question about a state asked by two services is one static method, never a private copy per service; a number is formatted and a price worked out in one place. Before writing a helper, search the project for one that exists.
- **Decisions without Godot don't live in `UI`.** Fractions of a bar, seconds left, chances, what can be picked — in `Service` / `Domain` with tests; `UI` draws what they return.
- **A number kept in step by hand is pinned by a test** that recomputes it from its source: a sum worked out by hand, a number repeated in a text or in another module's constant.
- **Nothing heavy on a first show.** A texture is read through `ArtLoader` and requested while the menu is up; a new shader is drawn once under the menu (`ShaderWarmUp`, the widget's `WarmUp(parent)` in `GameLevel._Ready`); a new saved state gets a filled sample in `SaveWarmUp`; a new window is timed by the `perf` scenario. Per frame nothing is rebuilt that did not change. The numbers to compare with: [tools/qa/perf-baseline.md](tools/qa/perf-baseline.md).
- **Entities have ids; references go by id.** Every entity has an `int Id` (from `IIdService`). A slot state (`<Name>State` in a `SingleRepository`) is a singleton identified by its type — it gets no `Id`; entities are the items *inside* states. An entity that refers to another stores its id (`ProductId`) plus a snapshot of what it shows (`ProductName`, `ProductPrice`) — never the object itself. Checks look the referenced entity up by id and compare the snapshot. An id is not a display number: if players see "Order #12" or "Planet 3", that's a separate field.
- **Wiring order.** In the `GameLevel` constructor: per module `State → Repository → Service → Factory`; then the `slots` list, `SaveService`/`NewGameService` over it, `NewGameService.Create()`. In `_Ready`/screens: `create → subscribe observers → AddChild` (subscribe before adding to the tree).
- **Observer pattern (both directions).** state → UI: a `Domain` state may extend `Common`'s `ObservableState<TObserver>`, mutate via methods that call `Notify(...)`, UI subscribes. UI → Level: a UI node publishes an `I<X>UIObserver` (it's a `Node`, so it keeps an `ObserverList<T>`) and the level listens to handle navigation. See the `add-observer` skill.
- **Game screen lifetime = one session.** `SaveService.Load`/`NewGameService.Create` replace state objects, so a UI subscribed before them watches stale objects. Hence: the main menu does Continue / New Game, *then* `GameLevel` creates the game screen (its UIs subscribe once in `_Ready`); returning to the menu saves and frees it (UIs unsubscribe in `_ExitTree`). Closing the window during play saves (`_Notification`). Never load or reset while a game screen is alive.
- **No `virtual` methods** — use `abstract` or an interface for extension points.
- **Tests are mandatory** for new/changed logic; keep them current, don't write redundant ones. Test `Service`/`Domain` (engine-free); mock `Common` interfaces (see the `add-tests` skill). Adapters in `Level/Adapter/` are engine-free and tested too.
- **Time and randomness behind interfaces** — `IClockService.Now`, `IRandomGeneratorService`; never `DateTime.Now`/`Random` in a Service.
- **Texts: English in code, translated via `locale/ru.po`.** English is the default language, Russian the second (picked in Settings). A plain control text is translated by Godot; a text with values goes through `Localize.Format(...)`, never `$"..."`; a word that changes its form in Russian (case, gender, plural) goes in as its own form's msgid (`"to the north"` ↔ «на север», not `"North"` ↔ «Север») or gets a whole template per value — never its base name glued in; a template without words (`"{0} {1}"`, `"{0}: {1}"`) is not an msgid — join texts that are already translated in code; a text drawn (`DrawString`) or measured (`GetStringSize`) is translated first, and a label showing what the player typed gets `AutoTranslateMode = Disabled`; add every new text to `ru.po`. `Domain`/`Service` return English, only `UI` translates: a `Domain`/`Service` text with values is a `GameText` (template + values, not for saved state), shown with `Localize.Format(text)`. Decimal numbers go through `Localize` ("0.5" / "0,5" — the separator is part of the `Language`). See [Texts and translation](src/Game/README.md#texts-and-translation); a new language — the `add-language` skill.
- **Everything the player sees is translated.** In Russian every visible text is Russian — UI, the game's title, data shown as is (an item's name), generated texts too: build them from texts that are in `ru.po`, never make up an English string that `ru.po` can't know. As they are stay only a language's own name (English, Русский) and texts without words (`1920 × 1080 (16:9)`).
- **Russian speaks to the player as «ты», never «вы»** («Нажми», «Выбери»; `TranslationTests.RussianSpeaksToThePlayerAsTy`).
- **No glyphs the game's font lacks** in any text (`★`, `→`, `▼`, `►`…): every label holding one makes the engine search the system's fonts — milliseconds a label. Draw such a mark (`Common/UI/StarMark`).
- **Prose for the player is plain** (hints, a tutorial's steps, explanations, the reasons a button refuses) — in English and in Russian: only words, commas and periods. No dashes, colons, arrows, quotes, `+` / `=` / `×` signs, no formulas ("+1 per second", "level × 20") — say it in words ("gives one more each second"); no numbers the player doesn't need; ordinals in words («с третьего уровня», not «3-го»). The compact stat lines of cards ("+4/s", "−0,5/с", "90%") keep their own style. List such texts in `TranslationTests.Prose()`.
- **No tautology in texts.** Don't repeat a word or idea within one text, or between texts the player sees together (a title and its body, a dialog and its buttons) — in English and in Russian.

## Code style
- 4 spaces, no tabs. Max 120 chars/line. No trailing whitespace. One trailing newline.
- Always use braces for blocks (except short `?:`).
- One blank line between methods and between distinct logical blocks (if/for/while, assignments vs `return`); no extra blanks between consecutive assignments.
- Max 3 levels of nesting — extract methods beyond that.
- `using` order, one group after another (no blank lines): project (`Game.*`) → BCL (`System.*`) → third-party (`Godot`, `Moq`, `NUnit`), aliases last; alias the secondary ones if names clash. IDE "sort usings" puts `System` first — don't apply it.
- Prefer simple solutions; add abstraction only when it pays off immediately. Follow SOLID without over-engineering.

## Working agreement
- Make a short plan before non-trivial changes; if a change is unclear or maybe unneeded, ask first with evidence.
- **Before "done":** is there such code in the project already (search first); what does the change cost a frame and on a first show, and was it measured (the `qa-shots` skill, "Timing"); was every changed screen looked at in both languages. What works is not rewritten without a reason.
- **Skills are mandatory.** If a project skill covers the task, invoke it via `Skill` *before* working, not after and not by hand: `add-module`, `add-screen`, `add-observer`, `add-persistable-state`, `add-tests` (every time tests are written or changed), `module-docs` (README changes), `run-godot` (a quick live check), `qa-shots` (screenshots of any visible UI change at real window sizes, in both languages — look at them; timing). After code changes always run `arch-check` and then `verify` (build + tests) — never replace them with a manual `dotnet build`/`dotnet test`.
- **README screenshots stay current.** Before a commit with a change the player can see on a screen the README shows (the menu, the settings, the game screen, the failed-save question — in English or Russian), run `tools/qa/readme.sh` and look at the pictures in `screenshots/`; commit them with the change. A new screen worth showing gets a shot in `tools/qa/scenarios/readme.cs.txt`, a line in `readme.sh` and a cell with a caption of about five words in the README's table (see the `qa-shots` skill).
- Be terse and concrete. When editing existing code, show only the changed lines with a little context, not the whole file.
