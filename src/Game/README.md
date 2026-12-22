# src/Game — architecture overview

This is the root of all C# code in the project. It hosts a **modular architecture**:
the game is assembled from independent feature modules that sit on a shared foundation
and are wired together in one place. The goal is to let you add a new feature by
following a ready-made pattern — without touching the others or reinventing the
structure each time.

Start here, then read the README of a specific layer:
- [Common/README.md](Common/README.md) — reusable infrastructure (the foundation).
- [Level/README.md](Level/README.md) — game assembly and screen switching.
- [Example/README.md](Example/README.md) — a sample feature module.
- [MainMenu/README.md](MainMenu/README.md) — the start menu (Continue / New Game / Settings / Quit).
- [Settings/README.md](Settings/README.md) — player settings: display mode, resolution, language.

Every player-facing text is English in code and translated from `locale/` — see
[Texts and translation](#texts-and-translation).

## Three roles

Everything splits into three parts with distinct responsibilities:

```
Common   — the tools        : storage, ids, randomness, files, serialization, translation, widgets
Modules  — the parts        : Example and your future features (one folder each)
Level    — the assembly shop : creates everything and decides which screen is active
```

Dependencies point strictly one way — toward the foundation:

```
Level ─────► Modules ─────► Common
(assembles)  (use it)       (knows nobody)
```

`Common` knows nothing about modules or `Level`. Modules only know about `Common`;
if one needs another's data, it declares an interface and `Level` adapts (see
[Between modules](#between-modules)).
`Level` knows about everyone — because its whole job is to connect them. This
direction keeps the architecture from "bleeding" and makes testing easy.

## Structure

```
src/Game/
  Common/     # foundation: infrastructure not tied to any game
  Level/      # composition root + level screens + cross-module adapters
  MainMenu/   # start menu UI (Continue / New Game / Settings / Quit)
  Settings/   # player settings: windowed / fullscreen, resolution, language (own file)
  Example/    # a sample feature module (template to copy)
  <YourFeature>/   # your modules go here
```

### Anatomy of a module

Every feature module is split into the same layers — top to bottom by dependency:

```
<Feature>/
  Domain/         # state data (no logic, no Godot)
  Service/        # feature logic via interfaces (no Godot → testable)
  UI/             # Godot nodes: draw and call the service
    Factory/      # builds the UI with dependency injection
```

Layer rule: **UI → Service → Domain/Common**. UI never touches the repository
directly, and logic never knows about Godot nodes. A detailed walkthrough is in
[Example/README.md](Example/README.md).

## Namespaces

The namespace mirrors the folder path with a `Game.Game` prefix:

```
src/Game/Example/Service/NoteService.cs   →   namespace Game.Game.Example.Service
src/Game/Common/Repository/...            →   namespace Game.Game.Common.Repository
```

(the double `Game` is `<assembly>.<src/Game folder>`; the assembly is named `Game`,
see `project.godot` → `[dotnet] project/assembly_name`).

## How it boots

1. Godot opens the main scene [../../level/game_level.tscn](../../level/game_level.tscn),
   whose root node is `GameLevel`.
2. In its constructor `GameLevel` creates the `Common` infrastructure and all modules
   (repositories, services, factories), lists the persistent states as slots and fills
   them via `NewGameService.Create()`; in `_Ready` it creates the menu and quit screens.
3. Continue / New Game loads or resets the states, *then* builds the game screen; Esc
   saves and returns to the menu, dropping the game screen.

The full control flow is in [Level/README.md](Level/README.md).

## Entities and ids

Everything the player can tell apart (an item, a unit, an order, a catalog entry, an
option of that entry) is an **entity with an `int Id`**, handed out by `IIdService`.

A **state** is not an entity. `NoteState`, `InventoryState` — one per game, kept in a
`SingleRepository`, identified by its type (the save file tags it with `_cls`); nobody
refers to it, so it has no `Id`. Entities are the items inside states
(`InventoryState.Items[i]`). If a singleton later becomes a collection, its elements get
ids then.

- **References go by id.** An entity that points at another stores the id
  (`ProductId`, `PlanetId`, an option's `Id`), never the object — states stay flat POCOs
  that serialize and load cleanly.
- **What it shows is a snapshot.** Next to the id, keep the values shown or charged at
  that moment (`ProductName`, `ProductPrice`). The source can change later; the snapshot
  records what was true then.
- **Checks look up by id, then compare the snapshot.** "Not found by id" and "found, but
  the name/price differs" are different problems — report them separately:

  ```csharp
  var product = catalog.FirstOrDefault(p => p.Id == item.ProductId);
  if (product == null)                       { /* referenced entity is gone */ }
  else if (product.Name != item.ProductName) { /* snapshot is stale or forged */ }
  ```

  An optional reference is a nullable id (`int? PromoCodeId`).
- **An id is not a display number.** If the player sees "Order #12" or "Planet 3", that is
  its own field (`Number`), with its own rules; don't reuse `Id` for it.

## Between modules

Modules never reference each other. When one module (the consumer) needs another's data:

1. The consumer declares an interface **in its own `Service`** in its own terms, e.g.
   `Shop/Service/IShopCatalog.cs` returning the consumer's DTOs.
2. An **adapter** in `Level/Adapter/` implements it over the other module's service
   (`IInventoryService`) and maps the types. Only `Level` knows both modules.
3. `GameLevel` passes the adapter to the consumer's service constructor.

Details — [Level/README.md](Level/README.md).

## Adding a new feature (in short)

1. Copy the [Example/](Example) folder to `src/Game/<YourFeature>/` and rename the classes.
2. Describe the state (`Domain`), the logic (`Service` via an interface), the screen
   (`UI` + `UI/Factory`).
3. Wire it up in [Level/GameLevel.cs](Level/GameLevel.cs); if the state must be
   saved, add a `StateSlot<T>` for it to the `slots` list (that's all persistence needs).
4. Host its UI in the game screen (following `ExampleLevel`).
5. Need another module's data? Interface in your `Service` + adapter in `Level/Adapter/`.
6. Write its texts in English and add each to [locale/ru.po](../../locale/ru.po) — see
   [Texts and translation](#texts-and-translation).
7. Cover the `Service` with tests (it doesn't depend on Godot) — see
   [tests/Game.Tests](../../tests/Game.Tests).

## Texts and translation

Every player-facing text is written in **English in code** and translated by Godot from
[locale/ru.po](../../locale/ru.po) (msgid = the English text, msgstr = Russian; registered in
`project.godot`). English is the default language, Russian the second; the player picks one in
[Settings](Settings/README.md), and `GameLevel` applies the saved one before building any screen.
- A plain text on a control is translated by Godot itself, and again on a language switch:
  `Text`, `TooltipText`, `PlaceholderText`, a dialog's `Title` / `DialogText` / button texts,
  `OptionButton` items. So is a data text shown as is (a display mode's name). Not a text drawn by
  hand (`DrawString`) or measured (`GetStringSize`): translate it first — `Localize.Text(...)`, or
  `Atr(Text)` for a control's own text (see [FitLabel](Common/UI/FitLabel.cs)).
- A text with values: `Localize.Format("Score: {0}", score)` — never `$"..."` or `+` (an
  interpolated string is a new msgid for every value). One whole sentence per template, so a
  translation can move the values. Write counts as `Items: {0}`, not `{0} items` — no plural forms
  to keep. A text kept outside a control: `Localize.Text("...")`. Helpers —
  [Localize](Common/UI/Localize.cs). A template without words (`"{0} {1}"`, `"{0}: {1}"`,
  `"{0} · {1}"`) is not an msgid: join texts that are already translated with
  `string.Format(CultureInfo.InvariantCulture, ...)` / `string.Join` — the words come from `ru.po`,
  only the punctuation from code.
- A word whose form changes with the sentence in Russian (a case, a gender, a plural) is never its
  base name glued into a template: it goes in as an msgid of that very form, so `ru.po` holds every
  form — `Localize.Format("Sent {0}", "to the north")` with `"to the north"` → «на север» (not
  `"North"` → «Север»). Or give each value a whole template; a fixed count is a whole text
  (`"3 free slots"`).
- A decimal number is shown in the language's format ("0.5" / "0,5", up to two decimals): pass the
  `double` to `Localize.Format` or show it with `Localize.Number(value)` — never `ToString()` or
  `Replace('.', ',')`. The separator is part of the [Language](Settings/Domain/Language.cs) and is
  set together with the locale (`GameLanguage.Apply`).
- A `Localize` text is translated once, when it is built; Godot re-translates only plain control
  texts. The language is switched in the main menu, where no game screen exists, so game UIs build
  their texts in the current language. A UI that stays on screen through a switch must rebuild its
  `Localize` texts on `NotificationTranslationChanged`.
- `Domain` / `Service` stay engine-free and return English; only `UI` translates. A service text
  with values reaches the UI as a [GameText](Common/Domain/GameText.cs) — the template and its
  values — (or as data the UI words), never as a sentence; the UI shows it with
  `Localize.Format(text)`. Not for saved state: keep the data, build the text when it is shown.
- Keep English short: Russian is ~25% longer and must fit the same place.
- The game speaks to the player as «ты» in Russian, never «вы» («Нажми», «Выбери», «Запусти»);
  English uses "you" and imperatives.
- Prose for the player — hints, a tutorial's steps, explanations, the reasons a button refuses — is
  plain in English and in Russian: only words, commas and periods. No dashes, colons, arrows,
  quotes, `+` / `=` / `×` signs, no formulas ("+1 per second", "level × 20"): say it in words
  ("gives one more each second"). No numbers the player doesn't need; ordinals in words («с
  третьего уровня», not «3-го»). A button is named without quotes («Нажми Сохранить»). The compact
  stat lines of cards ("+4/s", "−0,5/с", "90%") keep their own style. List every such text in
  `Prose()` of [TranslationTests](../../tests/Game.Tests/Locale/TranslationTests.cs).
- No glyphs the game's font lacks (`★`, `→`, `▼`, `►`…) in any text: every label holding one makes
  the engine search the system's fonts — milliseconds a label. Draw such a mark
  ([StarMark](Common/UI/StarMark.cs)).
- Every visible text must read in the player's language — also generated ones: build them from
  texts that are in `ru.po` (a random name is picked from a list of translated words), never make
  up an English string that `ru.po` can't contain. The game's title too: the menu's `Game` and
  `config/name` (the window title, which Godot re-translates on a switch as well). As they are stay
  only a language's own name (English, Русский) and texts without words (`1920 × 1080 (16:9)`);
  logs (`GD.PushError`) are not for the player and stay English.
- Godot's own texts are English and not in `ru.po`: the right-click menu of a `LineEdit` /
  `TextEdit` (Cut, Copy, Paste, Undo… and technical submenus). Turn it off —
  `ContextMenuEnabled = false`, the Ctrl+C / Ctrl+V / Ctrl+Z shortcuts still work — or, if the
  field needs it, add its texts to `ru.po` (Godot translates them by the same msgids). A label that
  shows what the player typed gets `AutoTranslateMode = Disabled`: a typed word that happens to be
  an msgid must not turn into its translation.
- No tautology: don't repeat a word or idea within one text, or between texts shown together (a
  title and its body, a dialog and its buttons) — in English and in Russian.
- Add every new text to `ru.po` (to every `locale/*.po`) under its module's comment, one line per
  msgid / msgstr. [TranslationTests](../../tests/Game.Tests/Locale/TranslationTests.cs) fail on an
  empty translation, a duplicate, a lost or broken `{0}`, a missing data text (list new data texts
  in `EveryDataTextIsTranslated`), a Russian text that says «вы», a prose text that is not plain
  (list new hints and reasons in `Prose()`) and on translations with different texts. Nothing
  checks that a text in code is in `ru.po` — check it yourself. A new language — the
  [add-language](../../.claude/skills/add-language/SKILL.md) skill.

## Principles worth keeping

- **One feature — one module folder.** Don't smear logic across the project.
- **Logic in `Service`, data in `Domain`/repository, presentation in `UI`.**
- **Depend on `Common` interfaces, not implementations** — that keeps code testable.
- **All wiring lives only in `Level`.** Modules don't create or reference each other.
- **Entities have ids; references are ids + snapshots.**
- **Texts are English in code; every one the player sees is translated.**
