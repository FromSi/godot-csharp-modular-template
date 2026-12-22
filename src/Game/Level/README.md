# Level — levels and the composition root

`Level` does two things: it **assembles the game** (creates services, repositories
and module factories in one place) and it **manages screens** (holds the current
level and notifies screens when it changes). Other modules don't start themselves —
this component brings them to life.

> The overall role of `Level` in the architecture and the dependency direction are in
> [../README.md](../README.md). This document covers how the component itself works.

## What it consists of

### 1. The list of levels — [Enum/Level.cs](Enum/Level.cs)
A simple enum of all game states. Add a screen — add a value.

```csharp
public enum Level { MainMenu, Main, Quit }
```

### 2. The composition root — [GameLevel.cs](GameLevel.cs)
The root `Node` of the main scene ([../../../level/game_level.tscn](../../../level/game_level.tscn)):

- **in the constructor** it creates all of the `Common` infrastructure and the
  modules (repositories, services, factories) — the one and only place the game is
  "assembled";
- **in `_Ready`** it applies the saved window settings and language (`GameWindow.Apply`,
  `GameLanguage.Apply` — before any screen is built, so every text appears in that language),
  adds the F11 / Alt+Enter hotkey node, creates the start screens (main menu, quit), subscribes
  them to level changes and opens `MainMenu`; then it warns in the log about a save file that is
  there and does not load (damaged, or written by a newer build — to the player it is only an
  inactive Continue) and starts the warm-ups (below); its last line calls `RunQaScenario()` — a partial
  method with no body, so the compiler drops the call. A screenshot run adds the body in a second
  file of the class for the time of the run (`tools/qa/shots.sh`, the
  [qa-shots](../../../.claude/skills/qa-shots/SKILL.md) skill); the level screens are kept in an
  [ObserverList](../Common/Domain/Observer/ObserverList.cs), so one may leave the list while the
  level changes;
- **`ContinueGame()` / `StartNewGame()`** load the save or reset every state slot, then
  build the game screen and open `Main` — so its UIs subscribe to the loaded / fresh
  states; **`ReturnToMenu()`** (Esc) saves, opens `MainMenu` and frees the game screen (it
  is rebuilt on the next entry) — or returns `false` and stays when the save failed;
  **`LeaveToMenu()`** leaves without saving (after the player confirmed);
  **`SaveGame()`** writes the save — also from `_Notification` when the window is closed
  during play.
- **`DropGameScreen()`** takes the game screen out of the tree at once (`RemoveChild`, then
  `QueueFree`): a queued node still runs until the frame ends, and the old screen must not run it
  against the next game's states. `LeaveToMenu()` calls it, and `EnterGame()` calls it first, so
  entering a game from a game (a restart) needs nothing more.
- **Save version** — the game's file is `SavePath`, `user://saves/game.save`. When a change makes
  the saves players have unreadable or unplayable (slots added or removed, new rules), give the
  file a new name (`game_v2.save`) and add the name it had to `OldSavePaths`: Continue reads only
  `SavePath`, so the new version starts with New Game, and `DeleteOldSaves()` removes the old
  files and their `.tmp` at the start (a failure is only logged). The list is empty until then.
- **Save failures** — `SaveGame()` returns `false`, logs `GD.PushError` with the reason
  (`SaveService.LastFailure`), sets `IsLastSaveFailed` and tells the game screen
  (`ShowSaveResult`); the next good save clears it, and so does a Continue that loaded — what is
  played then is what the file holds. The menu shows "Could not save the game" while it is set
  (after an exit without saving).
- **Save format** — a player's file is read by every later build.
  [SaveCompatibilityTests](../../../tests/Game.Tests/Level/SaveCompatibilityTests.cs) load the files
  in [tests/Game.Tests/Level/Saves/](../../../tests/Game.Tests/Level/Saves), written by the game
  itself and never edited: `game.save` (every slot filled), `settings.json` and
  `settings_numbers.json` (the same settings with the enum by name and, as older builds wrote it,
  by number), and `enum_names.txt`, every member of every saved enum — lines are only added. A
  slot moved, a state class or a saved property renamed, an enum member renamed or removed fails
  there, not in a player's game: such a change needs a new save version (above) and a new file.
- **Warm-ups** — in `_Ready`, once the menu is up, on worker threads:
  [SaveWarmUp](SaveWarmUp.cs)`.Run(converter)` writes and reads one filled sample of every slot's
  state, so the JSON library learns the types there and not in the first save of the game (a new
  saved state gets a sample: no empty list, nothing `null` —
  [SaveWarmUpTests](../../../tests/Game.Tests/Level/SaveWarmUpTests.cs));
  [CodeWarmUp](../Common/Service/CodeWarmUp.cs)`.Run(assembly)` compiles the game's methods
  (desktop only). A game with a shader or a big texture of its own adds its `WarmUp(this)` /
  `Preload()` there — see "Warm-ups" in [Common](../Common/README.md).
- **Settings** — a separate `SaveService` over the `SettingsState` slot alone, path
  `user://settings.json`, loaded once in the constructor (fresh when missing). New Game never
  touches it. A write that fails is logged (`GD.PushError`, handed to
  [SettingsFileStore](Adapter/SettingsFileStore.cs) as a plain `Action<string>` — the adapter
  stays engine-free): the choice holds until the game is closed. See [Settings](../Settings/README.md).
- **in `_ExitTree`** (the game closing, whichever way: Quit, the window closed, `--quit-after`) it
  takes the loads requested ahead but never used (`ArtLoader.ReleaseAll`: Godot drops an untaken
  load unfreed — "ObjectDB instances were leaked at exit") and finalizes the C# wrappers already
  dropped while Godot's C# still runs (`GC.Collect`, `WaitForPendingFinalizers`): one finalized
  during its shutdown leaks its object ("Leaked unsafe reference") or trips the FATAL on
  `script_bindings`.

Switching happens via `OpenLevel(...)` / `OpenPreviousLevel()`: they change
`CurrentLevel` and notify observers.

```csharp
public void OpenLevel(Enum.Level level)
{
    var oldLevel = CurrentLevel;
    CurrentLevel = level;
    PreviousLevel = oldLevel;
    Notify(level, oldLevel); // pokes every ILevelObserver
}
```

### 3. The root contract — [IGameLevel.cs](IGameLevel.cs)
The interface through which screens "talk" to the root: they read the current level,
ask to switch, and enter / leave the game (`ContinueGame`, `StartNewGame`, `ReturnToMenu`,
`LeaveToMenu`, `SaveGame`, `IsLastSaveFailed`). Screens depend on the interface, not on the concrete `GameLevel` —
which makes them easier to test and reuse.

### 4. The observer — [Observer/ILevelObserver.cs](Observer/ILevelObserver.cs)
A single method, called on every level change. The screen decides what to do: show
itself, hide, free resources, etc.

```csharp
void OnLevelOppened(Enum.Level newLevel, Enum.Level oldLevel);
```

### 5. Level screens
A screen is a `Node` (usually a `Control`) that implements `ILevelObserver`. Two
lifetimes:

- **Session screens** — created once in `_Ready`, live until exit:
  - **[QuitLevel.cs](QuitLevel.cs)** — no UI: when switching to `Quit` it closes the game.
    An example of a "logical" level.
  - **[MainMenuLevel.cs](MainMenuLevel.cs)** — hosts the [MainMenu](../MainMenu/README.md)
    UI (Continue — inactive without a save that loads — / New Game / Settings / Quit) and turns
    its intents into `ContinueGame()` / `StartNewGame()` / `OpenLevel(Quit)`; Settings shows the
    [Settings](../Settings/README.md) screen over the menu. A Continue that fails (the file
    stopped loading since the menu opened) refreshes the button, which goes inactive.
- **Game screen** — created by `GameLevel.EnterGame()` after the states were loaded or
  reset, freed by `ReturnToMenu()`:
  - **[ExampleLevel.cs](ExampleLevel.cs)** — shows itself on `Main`, hosts the
    [Example](../Example/README.md) module's UI via its factory, and **listens to that UI**
    (`IExampleUIObserver`) to handle Save and Menu; Esc does the same as Menu. This is the
    UI → Level direction: the UI reports intent, the level decides. When the save on the way
    out fails, it warns "Recent progress will be lost." in a
    [ConfirmDialog](../Common/UI/ConfirmDialog.cs) (Leave → `LeaveToMenu()` / Stay; Esc or a click
    past the window stays too).

Why the game screen is rebuilt: `SaveService.Load` / `NewGameService.Create` replace the
state objects. A UI that subscribed in `_Ready` stays subscribed to the objects of *its*
session; building the screen after the load and freeing it on exit keeps that true without
any re-subscribe code. Never load or reset while the game screen exists.

### 6. Adapters — [Adapter/](Adapter)
Modules don't know each other. When one needs another's data, it declares an interface
in its own `Service` layer, and `Level` implements it over the other module's service:

```csharp
// Shop/Service/IShopCatalog.cs — the consumer's view, in its own types
public interface IShopCatalog
{
    IReadOnlyList<ShopItem> GetItems();
}

// Level/Adapter/InventoryShopCatalog.cs — the only place that knows both modules
public class InventoryShopCatalog : IShopCatalog
{
    private readonly IInventoryService _inventoryService;

    public InventoryShopCatalog(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    public IReadOnlyList<ShopItem> GetItems()
    {
        return _inventoryService.GetAll()
            .Select(item => new ShopItem { Id = item.Id, Name = item.Name, Price = item.Price })
            .ToList();
    }
}

// GameLevel constructor
_shopService = new ShopService(_shopRepository, new InventoryShopCatalog(_inventoryService));
```

Live example: [SettingsFileStore](Adapter/SettingsFileStore.cs) implements Settings'
`ISettingsStore` (the module wants "save me", it does no file I/O) over the settings
`SaveService`.

The consumer's tests mock `IShopCatalog`; the adapter itself is engine-free and can be
tested in `tests/Game.Tests/Level/Adapter/` when the mapping has logic. The same shape works
for callbacks the other way (`IShopPurchaseListener` implemented over another module's service).

## Initialization order

Wiring follows a strict order so dependencies always exist before they're used.

Per module, in the `GameLevel` **constructor**: `State → Repository → Service → Factory`
(create the state, put it in a repository, hand the repository to the service, hand the
service to the factory). Repositories start empty: the `slots` list (one `StateSlot<T>` per
persistent state) is built after them, then `SaveService` / `NewGameService` over it, and
`NewGameService.Create()` fills every repository. Factories that need `SaveService` come last.

Per screen, in `GameLevel._Ready` (and inside a screen's own `_Ready`):
`create → subscribe observers → AddChild`. Subscribe **before** adding to the tree so no
early event is missed. See `ExampleLevel._Ready`, which builds the UI via its factory,
subscribes to it, then adds it.

## Control flow

```
Godot launches game_level.tscn
        │
        ▼
GameLevel (constructor)  → assembles services/modules/factories
        │
        ▼
GameLevel._Ready()       → applies window + language, creates the menu + quit screens,
                           OpenLevel(MainMenu), warns about a save that does not load,
                           starts the warm-ups (SaveWarmUp, CodeWarmUp) on worker threads
        │
        ▼
Continue / New Game      → Load() or NewGameService.Create(), build ExampleLevel, OpenLevel(Main)
        │
        ▼
Esc / Menu               → save ok: OpenLevel(MainMenu), drop ExampleLevel
                           save failed: "Recent progress will be lost." Leave → LeaveToMenu() / Stay
Window close             → save (failure only logged)
Menu Quit                → OpenLevel(Quit)
Exit (any way)           → _ExitTree: release untaken loads, finalize dropped wrappers
        │
        ▼
GameLevel.Notify(...)    → OnLevelOppened on every observer
        │
        ├─ MainMenuLevel: Visible = (newLevel == MainMenu), refresh Continue + save warning
        ├─ ExampleLevel:  Visible = (newLevel == Main)
        └─ QuitLevel:     if (newLevel == Quit) GetTree().Quit()
```

## Adding your own screen

1. Add a value to [Enum/Level.cs](Enum/Level.cs) (e.g. `Menu`).
2. Create a screen class (a `Control` subclass implementing `ILevelObserver`); take
   `IGameLevel` in the constructor and, if it has UI, the module's factory. Reference —
   [ExampleLevel.cs](ExampleLevel.cs).
3. Session screen (menu, settings): in `GameLevel._Ready()` create it, add it to
   `_observers` and to the tree. Game screen content (HUD, inventory): host it inside the
   game screen built in `EnterGame()`, so it lives exactly one session.
4. Switch to it from anywhere: `_gameLevel.OpenLevel(Enum.Level.Menu)`.

> A screen is only about "when to show". The feature itself (data, logic, layout)
> lives in a separate module folder — see [Example](../Example/README.md) and
> [../README.md](../README.md).
