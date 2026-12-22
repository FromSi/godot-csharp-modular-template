# Common — reusable infrastructure

The foundation of the project: generic, game-agnostic building blocks that feature
modules are built on — state storage, id generation, random numbers, file handling,
serialization, text translation and shared UI widgets.

> How `Common` relates to modules and `Level`, and why dependencies point at it —
> see [../README.md](../README.md). This document covers only the contents of `Common`.

Almost everything is described through interfaces (`ISingleRepository`, `IIdService`,
`IJsonStateFileHandlerService`, …), so tests can swap implementations for mocks
(example — [SaveServiceTests](../../../tests/Game.Tests/Common/Service/SaveServiceTests.cs)).
One rule: **there is no game-specific logic in `Common`** — only generic mechanisms
that could be dropped into another project unchanged.

## Structure

```
Common/
  Domain/                 # shared value objects and states
    IdState.cs            #   counter for generating unique ids
    Color.cs              #   a color that doesn't depend on Godot
    GameText.cs           #   a text for the player: English template + values, translated in UI
    Rect.cs               #   a rectangle that doesn't depend on Godot
    PopupPlacement.cs     #   where a card beside an anchor goes, and the scale at which it fits
    Observer/             #   observers: a base for states, a list for everything else
      IObservableState.cs / ObservableState.cs
      ObserverList.cs
  Enum/
    FileError.cs          #   result codes for file operations
    ButtonState.cs        #   a button's states, for UITheme.ButtonBox
    FieldState.cs         #   a text field's states, for UITheme.FieldBox
    OutlineStyle.cs       #   how an Outline marks a picture: none, a pulse, a march of dashes
    PulseCaption.cs       #   where a PointerPulse's caption sits by its control
  Repository/             # in-memory state storage
    ISingleRepository.cs / SingleRepository.cs         # a single state
    ICollectionRepository.cs / CollectionRepository.cs # a keyed collection
    IRepositoryIndex.cs / RepositoryIndex.cs           # secondary indexes
  Service/                # reusable services
    IIdService.cs / IdService.cs                # hands out the next id
    IRandomGeneratorService.cs / RandomGeneratorService.cs  # random numbers
    IOsService.cs / OsService.cs               # production/debug flag
    IClockService.cs / ClockService.cs         # current time
    IEventQueue.cs / EventQueue.cs             # events kept until the UI takes them
    CodeWarmUp.cs         #   compiles the game's methods ahead, on a worker thread
    IStateSlot.cs / StateSlot.cs  # one persistent state: save, restore, reset
    SaveService.cs        #   central save/load of all slots
    NewGameService.cs     #   reset all slots to a fresh game
    FileHandler/          #   reading/writing files (low-level)
    JsonConverter/        #   serializing states to JSON
  UI/                     # shared Godot widgets (UI layer)
    Localize.cs           #   translate texts (plain / with values), format decimal numbers
    UITheme.cs            #   the shared look: colors, style boxes, the theme of stock controls
    UIButtons.cs, UIModal.cs, ConfirmDialog.cs, CornerBadge.cs    # buttons and windows in that look
    PanelText.cs, FitLabel.cs, FloatingText.cs, StarMark.cs       # texts and marks
    GameButtons.cs, DoubleClickGuard.cs, ClickCatcher.cs          # how clicks are answered
    StepProgress.cs, PointerPulse.cs, UIPulse.cs                  # progress and "press here"
    ScaleToFit.cs, ScaledNinePatch.cs, Backdrop.cs, Outline.cs    # layout and pictures
    PopupPlacer.cs        #   puts a card beside its anchor, inside the screen
    ArtLoader.cs          #   big textures loaded ahead on a worker thread
    ShaderWarmUp.cs       #   a widget's shader compiled under the menu, not at its first show
    SpriteSheet.cs        #   a picture sheet cut into equal tiles: icons by number
```

## UI — shared widgets (`UI/`)

Godot widgets reused by several module UIs live here. It is a UI layer: Godot API is allowed, game
logic is not, and only `UI` code and `Level` screens may use it. Every widget is built in code and
knows no module.

- **[UI/Localize.cs](UI/Localize.cs)** — `Text(text)` / `Format(template, values…)` /
  `Format(GameText)` translate an English text by `locale/*.po` (string values too, a `GameText`
  value is formatted itself; `""` stays `""`). `Number(value)` shows a decimal number with up to two
  decimals and the language's separator ("0.5" / "0,5"), and `Format` does the same with a `double`
  / `float` value (`{0:0.0}` keeps its own format); a negative number gets the minus sign "−". The
  separator comes with the language (`UseDecimalSeparator`, called by
  [GameLanguage](../Settings/UI/GameLanguage.cs)); whole numbers and dates have no language format.
  For texts with values and outside controls; a control's plain `Text` is translated by Godot
  itself. See [Texts and translation](../README.md#texts-and-translation).
- **[UI/UITheme.cs](UI/UITheme.cs)** — the shared look, see [The look](#the-look--uitheme) below.

| File | What it does | Take it when |
|------|--------------|--------------|
| [UI/UIButtons.cs](UI/UIButtons.cs) | `Create(text, fontSize)`: a button in the shared look that never takes the keyboard focus (it looks the same on a screen without the theme); `Label(text, color, fontSize)`: a label that ignores the mouse; `Outlined(label)`: a dark line round its text, so it reads over a picture or a bright plate | a window's own buttons and labels |
| [UI/UIModal.cs](UI/UIModal.cs) | `Build(owner, size, onClose)`: a dim `ClickCatcher` and a centered panel in the window frame, returns the column for the content; `Header(column, title, onClose, extra, trailing)`: the title, optional controls, the "Close" button and a line under them | any window over a screen (settings, a shop, a journal) |
| [UI/ConfirmDialog.cs](UI/ConfirmDialog.cs) | `new ConfirmDialog(title, text, okText, cancelText)`, `Open()`, event `Confirmed`: OK, Enter or Space confirm; Cancel, Esc or a click past it only close. Top level: covers the screen wherever it is added. Alt+Enter stays the fullscreen hotkey | a yes / no question — instead of the engine's `ConfirmationDialog`, which is a window of its own look |
| [UI/CornerBadge.cs](UI/CornerBadge.cs) | `new CornerBadge(right, top)` added to a button, `SetText("+3")`: a small plate in the button's top-right corner, growing leftward with its text, hidden while the text is empty | a count on a button: things to take, news to read |
| [UI/PanelText.cs](UI/PanelText.cs) | font sizes (`Tiny` … `Title`) and labels that ignore the mouse: `Line` (one line, cut with "…"), `Wrapped`, `Hint` (tiny, dark, right-aligned); `Set` / `SetVisible` touch a node only when the value changed; `IgnoreMouse(node)` for everything under a card but its buttons | a panel or card with many labels, refreshed often |
| [UI/FitLabel.cs](UI/FitLabel.cs) | a one-line label that shrinks its font until the text fits its width (down to a minimum, then "…"); fits the translated text, again on a language switch; `ShowText(text)` for a new text | a value or name of unknown length must not widen or wrap its row |
| [UI/FloatingText.cs](UI/FloatingText.cs) | a short upper-case text at the pointer (`AtPointer`) or a point (`At`): pops, rises for 2 s, fades, frees itself; a newer one draws over the older, `StackUnder` puts texts of one moment in a column. A screen adds `CreateLayer()` so its texts go with it | saying at once what just happened or why a click was refused |
| [UI/GameButtons.cs](UI/GameButtons.cs) | `AnswerAtOnce(button, reason)`: the button acts on the press, and while disabled a click shows the reason at the pointer in `UITheme.Error` | a button can be unavailable and its tooltip is too slow an answer |
| [UI/DoubleClickGuard.cs](UI/DoubleClickGuard.cs) | `Swallows(event, state)` in a window's `_Input`: true for the second press of a double click when the first one changed what the window shows | a click opens, closes or moves a window on, and a double click must not also press what appears |
| [UI/ClickCatcher.cs](UI/ClickCatcher.cs) | a full-rect control behind a window, menu or card: stops the mouse, raises `Clicked` on a press of the left, right or middle button (not the wheel, not a move); `new ClickCatcher(color)` also dims what is under it | something closes on a click past it and nothing under it may be pressed |
| [UI/PopupPlacer.cs](UI/PopupPlacer.cs) | `Beside(card, anchor, gap, smallestScale)`: puts a control right of an anchor rect, left of it when the right has no room, inside the screen; a card bigger than the screen is scaled down to fit whole. The math is [Domain/PopupPlacement.cs](Domain/PopupPlacement.cs) | a card or menu pops up next to an icon or a button |
| [UI/StepProgress.cs](UI/StepProgress.cs) | a segmented bar, one segment per step: passed ones filled, the current one filling from the left with a flash per action done, a pulse when a step is passed; `SetProgress(current, total, fraction, doneKey)` | progress through a known number of steps (a guide, a quest) |
| [UI/PointerPulse.cs](UI/PointerPulse.cs), [Enum/PulseCaption.cs](Enum/PulseCaption.cs) | `Set(control, isOn, caption, place)`: a pulsing `Highlight` frame over a control with a tag naming what to press ("LMB"; an msgid — add it to `ru.po`), placed by `PulseCaption`; `TagRect` tells where the tag is | pointing the player at the next control to press |
| [UI/UIPulse.cs](UI/UIPulse.cs) | `Wave` (−1 … 1 once a second, from the clock) and `WhiteLine`, a color fading with it | several "can be taken now" marks drawn by hand must pulse in step |
| [UI/StarMark.cs](UI/StarMark.cs) | a five-pointed star drawn as a polygon, as big as a text of its font size | a star (or any mark) the font has no glyph for: a missing glyph sends the engine through the system fonts, milliseconds a label |
| [UI/ScaleToFit.cs](UI/ScaleToFit.cs) | holds one control at its natural size, scaled down as a whole (never up) when its box is smaller; placed by `verticalShare` (0 top, 0.5 centre, 1 bottom); `UnderHeader(content)` for a panel's body | a block must stay whole at any window size instead of scrolling or wrapping |
| [UI/ScaledNinePatch.cs](UI/ScaledNinePatch.cs) | a `StyleBox` nine-patch from a sheet drawn `textureScale` times sharper than shown: the ends keep their 1× size (a `StyleBoxTexture` would draw them that many times as thick), optional tint and hollow middle | frames and button plates drawn at 2× / 4× for QHD and 4K |
| [UI/Backdrop.cs](UI/Backdrop.cs) | a picture behind a whole screen: covers its rect keeping the aspect, dimmed (`dim`) and blurred by showing a fixed mipmap level (`blur`); one shader for every backdrop, `WarmUp(parent)` compiles it ahead | a screen's background; the texture must be imported with mipmaps |
| [UI/Outline.cs](UI/Outline.cs), [Enum/OutlineStyle.cs](Enum/OutlineStyle.cs) | an outline round a picture's opaque parts, found on the GPU from its transparency — see below | marking a picture of any shape: "pick this" (`Pulse`), "this one is picked" (`March`) |
| [UI/SpriteSheet.cs](UI/SpriteSheet.cs) | a sheet of equal tiles: `Get(index)` / `Get(column, row)` give a tile (an `AtlasTexture` made once), `CreateIcon(index, size)` a ready icon, `Preload()` reads the sheet ahead — see below | the game's icons or pictures come as one sheet |
| [UI/ShaderWarmUp.cs](UI/ShaderWarmUp.cs) | `Show(parent, item)`: adds a canvas item, lets it draw for ten frames and frees it — see [Warm-ups](#warm-ups--nothing-heavy-on-a-first-show) | a widget draws with a shader of its own: its `WarmUp(parent)` shows a small one under the menu |
| [UI/ArtLoader.cs](UI/ArtLoader.cs) | `Request(path)` hands a big texture to Godot's threaded loader, `Load<T>(path)` takes it (waiting for the rest, or loading at once when never requested), `ReleaseAll()` frees the loads nobody took | the first use of a big sheet would stall a frame: request it while the menu is up |

### The look — UITheme

[UI/UITheme.cs](UI/UITheme.cs) is the one place the look comes from:

- **colors** — `Background`, `Panel`, `PanelBorder`, `Text`, `MutedText`, `HintText`, `Error`,
  `Highlight` (neutral greys out of the box);
- **style boxes** — `ButtonBox(state)` (a button's plate: normal, under the mouse, pressed,
  disabled — [Enum/ButtonState.cs](Enum/ButtonState.cs)), `FieldBox(state)` (a text field's box:
  normal, focused, read-only — [Enum/FieldState.cs](Enum/FieldState.cs); as tall as a button; the
  focused one is only a `Highlight` frame, Godot draws it over the other two),
  `WindowFrame(padding)`, `PanelFrame(background, padding)` (a small panel, a drop-down's list),
  `TooltipBox()`, `Divider(inset)` (the line parting blocks) and `Box(…)`, a flat box of any colors;
- **`Create()`** — a Godot `Theme` for stock controls: `Button` / `OptionButton` (the four states,
  no focus frame), their and `CheckBox`'s text colors, `PopupMenu` (a drop-down's list and its
  hovered row), `LineEdit` (the three boxes; the text, the read-only text, the placeholder quieter
  than the text, the selection as the text's colors swapped, the caret — a `SpinBox`'s field takes
  them too), `Label`, the tooltip. The other stock controls (`TextEdit`, `HSlider`, `ProgressBar`,
  scroll bars) keep Godot's look. A screen sets it on its root control
  (`Theme = UITheme.Create();`) — a theme passes down only through parent controls, so each screen
  root sets it itself (the menu, the settings, a game screen). `Tooltips()` is the tooltip alone,
  for a screen that draws everything else itself; `StyleButton(button)` puts the look on one button.

`UIButtons`, `UIModal`, `ConfirmDialog`, `CornerBadge` and `Create()` build no style box of
their own — every one comes from the methods above. **A game with its own look changes only
`UITheme.cs`**: other values for the colors, and for pictures instead of flat boxes the methods
return its frames (they return a `StyleBox`: a [ScaledNinePatch](UI/ScaledNinePatch.cs) cut from
the game's sheet fits, `Divider` may return a `TextureRect`). Screens and widgets stay as they are.

### Sheets — SpriteSheet

One PNG with equal tiles instead of a file per icon. The class that knows what is where on the
sheet keeps it as a static field, next to the table "what → tile number":

```csharp
public static class ItemIcons
{
    public const int Coin = 0;      // tiles are numbered left to right, top to bottom
    public const int Key = 1;
    public const int Potion = 5;    // second row of a sheet four tiles wide

    private static readonly SpriteSheet Sheet = new("res://assets/items.png", 64, 64);

    public static void Preload() => Sheet.Preload();                    // while the menu is up
    public static TextureRect Create(int icon, int size) => Sheet.CreateIcon(icon, size);
    public static AtlasTexture Get(int icon) => Sheet.Get(icon);        // for a hand-drawn control
}
```

- The tile's size is in the texture's pixels, width and height apart (`new SpriteSheet(path, 128,
  96)`); the columns come from the sheet's width. A number or a column / row past the sheet
  throws with the sheet's path and size in the message — a wrong table shows at once.
- `CreateIcon` shows the tile whole in a square of `size`, its aspect kept; it ignores the mouse.
- The sheet is loaded on the first tile asked for, through [ArtLoader](UI/ArtLoader.cs): after
  `Preload()` it is read on a worker thread, and the first icon waits for nothing.
- **Import the sheet with mipmaps** (`mipmaps/generate=true` in its `.import`, or Import dock →
  Mipmaps → Generate). Godot imports a new PNG without them, and then an icon shown smaller than
  its tile is sampled from the full-size picture: thin lines flicker and break. Checked on a sheet
  of 128 × 96 tiles shown at 20 and 40 px: without mipmaps every filter gives the same jagged
  picture; with them the project's filter gives a smooth one.
- **No `TextureFilter` on the icon.** `project.godot` sets
  `textures/canvas_textures/default_texture_filter=2` (linear with mipmaps), and a control takes
  it through its parents: the same sheet drawn with the default and with an explicit
  `LinearWithMipmaps` came out pixel for pixel alike. Set a filter on a node only to differ from
  the project (`Linear` switches the mipmaps off for it).
- Mipmaps mix a tile with what is next to it: leave a few transparent pixels round every tile's
  picture, or a small icon gets a line of its neighbour's color.

**Outline.** A `Node2D` added to its host and drawn over it; the host paints its picture once more
into it and tells the rect round all of it:

```csharp
_outline = new Outline(canvas => canvas.DrawTextureRect(texture, rect, false), () => rect);
AddChild(_outline);
_outline.Set(OutlineStyle.Pulse, UITheme.Highlight);   // None frees its viewport
_outline.Redraw();                                      // the picture changed: bake again
```

The ring is baked, not drawn live: a `SubViewport` renders the copy as a mask (what is at least
about half opaque; a stray speck is not the picture), measures each pixel's distance to it and
writes the line, the glow and the dashes' phase into a texture; every frame only that texture is
drawn. It bakes again on `Redraw()`, when the box changes or the host moves on screen, and waits
while the host is hidden. Sizes are in the UI's units, so the line is as thick at any resolution
(never under two screen pixels). A game that uses outlines calls `Outline.WarmUp(this)` in
`GameLevel._Ready()` — see [Warm-ups](#warm-ups--nothing-heavy-on-a-first-show).

### Warm-ups — nothing heavy on a first show

The first time costs more than every next one: a shader is compiled when it first draws, a method
when it is first called, a texture is read when first shown. Done at that moment it is a dropped
frame (or ten) in the game; done while the menu is up nobody sees it.

- **Shaders — [UI/ShaderWarmUp.cs](UI/ShaderWarmUp.cs).** `Show(parent, item)` adds the item to the
  tree, lets it draw for ten frames (drawn ones: a minimized window compiles nothing) and frees it.
  A widget with a shader of its own keeps the shader in a static field and gets a
  `WarmUp(Node parent)` that shows a small instance of itself — `Outline.WarmUp`, `Backdrop.WarmUp`.
  **The game that draws the widget calls it** in `GameLevel._Ready()`, after
  `OpenLevel(Enum.Level.MainMenu)`, with `this` as the parent: `GameLevel` is under the menu's canvas
  layer, so the speck is covered by the menu's screen. The template's example draws neither an
  outline nor a backdrop, so `GameLevel` calls neither — a warm-up of what is never drawn is only
  work.
- **Code — [Service/CodeWarmUp.cs](Service/CodeWarmUp.cs).** `Run(assembly)` has every method of the
  assembly compiled (`RuntimeHelpers.PrepareMethod`), nothing is called: no static constructor and
  no static field's initializer runs ([CodeWarmUpTests](../../../tests/Game.Tests/Common/Service/CodeWarmUpTests.cs)
  prove it). `GameLevel._Ready()` starts it on a worker thread, on desktop only
  (`OS.HasFeature("pc")` — the phones' runtime was not checked). New code needs nothing added.
- **The save's JSON** — `SaveWarmUp` in [../Level/README.md](../Level/README.md): it knows the
  modules' states, so it lives there.
- **Textures** — `ArtLoader.Request(path)` while the menu is up (the table above).

What it gives is measured by the `perf` scenario; the numbers are in
[tools/qa/perf-baseline.md](../../../tools/qa/perf-baseline.md) (the `qa-shots` skill, "Timing").

**Exit.** `GameLevel._ExitTree()` calls `ArtLoader.ReleaseAll()` — Godot drops a threaded load
nobody took without freeing it ("ObjectDB instances were leaked at exit").

Move a widget here once a second module needs it; until then keep it in the module's `UI`.

## Repository — state storage

A repository is an in-memory store of state objects. Modules don't keep data in
their own fields — they put it in a repository, so state is easy to fetch, update
and save to disk.

### SingleRepository — a single state
For entities there is exactly one of: settings, progress, the active camera.

```csharp
var repo = new SingleRepository<IdState>();
repo.Update(new IdState { Counter = 1 });
var state = repo.GetOne();   // throws if not initialized
```

### CollectionRepository — a keyed collection
For many entities of one type (units, items, planets) — a `key → state` dictionary:

```csharp
var repo = new CollectionRepository<int, ItemState>();
repo.Update(item.Id, item);
var all = repo.GetAll();
```

### RepositoryIndex — secondary indexes
When you need to look up not by the primary key but by another field (e.g. all items
of a given player). An index supports that lookup and **updates itself** on every
`Update`/`DeleteAll`:

```csharp
var byOwner = repo.AddIndex(item => item.OwnerId); // index "items by owner"
repo.Update(item.Id, item);                        // the index updates automatically
var playerItems = byOwner.GetAll(ownerId);
```

## Service — reusable services

### IdService — [Service/IdService.cs](Service/IdService.cs)
Hands out the next unique `int` id (via `IdState` in a repository). Needed when you
create entities and assign them identifiers.

### RandomGeneratorService — [Service/RandomGeneratorService.cs](Service/RandomGeneratorService.cs)
Random numbers: `RandiRange(from, to)` and `SetSeed(seed)`. Behind an interface, so
it's easy to mock or fix the seed for reproducibility in tests. A test that plays many steps
takes [SeededRandom](../../../tests/Game.Tests/Common/Service/SeededRandom.cs) instead of a mock:
the same seed gives the same rolls everywhere, and `Clone()` goes on exactly like the original.

### OsService — [Service/OsService.cs](Service/OsService.cs)
Answers a single question — `IsProduction()` — and is the one `Common/Service` class
that intentionally touches the Godot API (hidden behind `IOsService` so the rest stays
engine-free). It reports production via `!OS.HasFeature("debug")`: the `debug` feature
is present when running from the editor (F5) and in debug exports, and absent only in a
**release export**. The file handler uses this to keep saves as plain, readable JSON
during development and encrypt them only in shipped release builds.

### ClockService — [Service/ClockService.cs](Service/ClockService.cs)
Current time: `Now`. Behind `IClockService`, so time-stamping logic can be tested with a
fixed or advancing clock (`clock.Setup(c => c.Now).Returns(...)`). Services never call
`DateTime.Now` directly. Live usage — [NoteService](../Example/Service/NoteService.cs) stamps
each change of the note.

### EventQueue — [Service/EventQueue.cs](Service/EventQueue.cs)
`Push(item)` keeps an event, `Drain()` returns everything pushed since the last call (oldest
first) and empties the queue. For what a service's step produced and the UI shows later — a tick
of a simulation gave three rewards, the screen shows three floating texts in its next frame:

```csharp
_events.Push(new RewardEvent(amount));     // a service, in its step (IEventQueue<RewardEvent>)

foreach (var reward in _events.Drain())    // the UI, once a frame in _Process
{
    FloatingText.At(…);
}
```

Take it instead of an observer when the events are many and short-lived, the producer must not
call into the UI in the middle of its step, or the reader is not there all the time: an observer
is told at once and must exist at that moment, a queue waits for a reader and gives each event
once. The queue is not saved (it is no slot): `GameLevel` creates it, hands it to the service and
the UI factory, and drains it where the game screen is dropped and before a new game — events of
one session must not show up in the next.

### FileHandler — the save system ([Service/FileHandler/](Service/FileHandler))
Reads and writes files. The key class is `JsonStateFileHandlerService`: it takes a
list of states, turns them into JSON and writes them to a file (and back).

```csharp
_fileHandler.Store([state], "user://saves/game.save");        // save
var s = _fileHandler.Load(path).OfType<IdState>().First();    // load
```

What matters when saving:
- `user://` is the OS-specific writable app folder.
- Every saved type must be **registered** in `JsonConverter`
  (`Register(typeof(...))`), otherwise the serializer silently skips it.
  `GameLevel` registers every state slot's type automatically — don't register by hand.
- In production the file is encrypted; in debug it's readable JSON (decided by `OsService`).
- A write never damages the old file: it goes to `<path>.tmp`, is read back and compared (an
  encrypted file is written out only on close), and only then renamed over the file
  (`IFileSystemService.Rename`). A full disk or a crash mid-write leaves the previous file;
  `Store` returns the `FileError`.
- The rename itself is not one step everywhere: on Windows the old file is deleted, then the new
  one moved. Cut between the two, the file is gone and the written, checked `<path>.tmp` is the
  only copy. `LoadUnfinished(path)` reads it and `FinishUnfinished(path)` moves it into place —
  called by `SaveService`, which alone can tell whether what it read is a whole save (below). A
  rename that fails leaves the `.tmp` where it is.
- A broken file (truncated, hand-edited, wrong shape) loads as an empty list, never an exception.
- The details (creating directories, encryption, `Godot.FileAccess`) are hidden
  behind the `IFileSystemService` / `IFileAccess` interfaces — which can be mocked too.

`Exists(path)` answers "is there a file?" without reading it (a file that exists may still
not load — `SaveService.CanLoad()` checks that). Live usage — [SaveService](Service/SaveService.cs).

### SaveService / NewGameService — state slots ([Service/SaveService.cs](Service/SaveService.cs), [Service/NewGameService.cs](Service/NewGameService.cs))
Every persistent state is an [IStateSlot](Service/IStateSlot.cs) — usually a
[StateSlot&lt;T&gt;](Service/StateSlot.cs) over a single-state repository plus a factory for the
fresh state. `GameLevel` lists the slots once; from that list:

- `SaveService.Save()` writes every slot's state to one file (slot order = file order) and
  returns `false` when it could not be written — the caller tells the player. It **never throws**:
  an exception under it (a `NaN` in a `double` stops the serializer) is a `false` too, and
  `LastFailure` keeps the reason for the log — the file error's name or the exception's type and
  message, empty after a good save;
- `SaveService.Load()` restores them — only if the file has exactly one state of the right
  type per slot, otherwise nothing changes (no half-loaded game); `CanLoad()` runs the same
  check without restoring and drives the menu's Continue;
- **a save cut off while replacing its file** (see FileHandler above): when the file is missing or
  doesn't match the slots, `Load()` / `CanLoad()` take the unfinished one, by the same check; a
  good file always wins over it. `Load()` then moves it into the file's place at once — the next
  write would start by writing over it. If that move fails, `Save()` tries it again first and,
  while it fails, **writes nothing** and returns `false`. `CanLoad()` moves nothing;
- `NewGameService.Create()` resets every slot to its fresh state (empty, or seeded);
- each slot's `StateType` is registered in the JSON converter.

```csharp
var slots = new List<IStateSlot>
{
    new StateSlot<IdState>(_idRepository, () => new IdState()),
    new StateSlot<InventoryState>(_inventoryRepository, InventorySeed.Create),
};
```

Repositories start empty; `GameLevel` calls `NewGameService.Create()` once after building
the slots, so every repository has a state before anything reads it. `Common` never
references concrete module states, and module services do no file I/O.

Data that must survive New Game (player settings) gets its own `SaveService` over its own
slot and path — see [Settings](../Settings/README.md).

A save written before a slot was added or removed no longer matches and is rejected as a
whole (Continue is inactive). Once players have saves, version the save path with such a change —
"Save version" in [../Level/README.md](../Level/README.md).

### JsonConverter — serialization ([Service/JsonConverter/](Service/JsonConverter))
`JsonConverterStateService` turns state objects into JSON and back (see the `Register`
rule above). The custom `Vector2JsonConverter` is an example of teaching the
serializer a non-standard type. What a file holds outlives the code that wrote it, so:

- **enums are written by name** (`"displayMode": "Fullscreen"`): a member added in the middle of
  an enum moves no saved value. A number of an older file is still read; a name the code no longer
  has makes the file "no states" — never rename or remove a member of a saved enum;
- **a property without a public setter is not written** — it is computed from the others
  (`IsDone => …`), and one met in an older file is skipped. A property that carries data has a
  setter (`{ get; set; } = []` for a collection);
- **a state is found by its class name alone** (`_cls`, no namespace): `Register` throws for two
  different types of one name — the second would replace the first, and no save of it would load.
  Registering the same type again is fine.

[SaveCompatibilityTests](../../../tests/Game.Tests/Level/SaveCompatibilityTests.cs) hold the format
in place with files the game wrote — see "Save format" in [../Level/README.md](../Level/README.md).

## Domain — shared data

- **[Domain/IdState.cs](Domain/IdState.cs)** — the id counter state (used by `IdService`).
- **[Domain/Color.cs](Domain/Color.cs)** — a color as a pure C# struct, not tied to
  `Godot.Color`. An example value object that can be serialized and tested outside
  the engine.
- **[Domain/GameText.cs](Domain/GameText.cs)** — a text a `Domain` / `Service` hands to the UI: the
  English template (an msgid) and its values (`new GameText("Level {0} reached", level)`; a value
  may be a `GameText` too), compared by value in tests. The UI shows it with
  `Localize.Format(text)`; never assemble the sentence in the service. Not for saved state: JSON
  reads the values back as raw elements, so keep the data and build the text when it is shown. See
  [Texts and translation](../README.md#texts-and-translation).

- **[Domain/Rect.cs](Domain/Rect.cs)** — a rectangle (`Position`, `Size`, `End`) on
  `System.Numerics.Vector2`, for layout math tested without the engine.
- **[Domain/PopupPlacement.cs](Domain/PopupPlacement.cs)** — where a card beside an anchor goes:
  `Beside(anchor, size, bounds, gap)` (right of the anchor, tops level; left when it would cross
  the right bound; then inside the bounds), `Inside(position, size, bounds)`,
  `FitScale(size, available, smallest)` (the scale at which the card fits whole: never above 1,
  not below `smallest`). A UI calls it through [UI/PopupPlacer.cs](UI/PopupPlacer.cs).

### Observer — state → UI reactivity ([Domain/Observer/](Domain/Observer))
`ObservableState<TObserver>` is the publisher side of the observer pattern: a state
extends it, exposes a specific observer interface, and calls `Notify(...)` when it
changes. Listeners (usually the UI) subscribe via `AddObserver` and react instead of
polling.

```csharp
public class ScoreState : ObservableState<IScoreStateObserver>
{
    public int Score { get; set; }
    public void Add(int points) { Score += points; Notify(o => o.OnScoreChanged(Score)); }
}
```

The observers are a private field, so an observable state is still a plain saved
POCO (it serializes fine). Mutate it through a method that calls `Notify(...)`. Note
that `SaveService.Load` / `NewGameService.Create` **replace** the state object, so a
subscriber is bound to one game session: the game screen is built after them and freed on
the way back to the menu (see [../Level/README.md](../Level/README.md)). Live example:
[NoteState](../Example/Domain/NoteState.cs).

**[ObserverList&lt;TObserver&gt;](Domain/Observer/ObserverList.cs)** is the list itself — `Add`
(once per observer), `Remove`, `Notify(o => o.On…())`. `ObservableState` keeps one inside; a
publisher that can't extend it (a UI node raising `I<X>UIObserver`, `GameLevel` with its
`ILevelObserver` screens) keeps one as a field. `Notify` walks a copy: an observer may remove
itself or another one while being told (the removed one is not told any more), one added during a
notification is told from the next.
