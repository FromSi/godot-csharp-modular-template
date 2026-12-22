---
name: add-persistable-state
description: Add a POCO state that can be saved and loaded (and reset on a new game). Use when adding save data, persistent settings/progress, or any serializable state.
---

# Add a persistable state

Persistence goes through **state slots**: one `StateSlot<T>` per saved state, listed once
in `GameLevel` ([src/Game/Level/GameLevel.cs](../../../src/Game/Level/GameLevel.cs)). That
single line makes the state saved, loaded, reset on "New Game" and registered for JSON —
nothing to touch in `Common` (`SaveService` / `NewGameService` work on slots only). Background:
the SaveService section in [src/Game/Common/README.md](../../../src/Game/Common/README.md).

Steps:

1. **Define the state** as a plain POCO in `<Module>/Domain/<Name>State.cs`
   (public get/set properties, sane defaults, no logic, no Godot):
   ```csharp
   public class InventoryState
   {
       public List<InventoryItem> Items { get; set; } = [];
   }

   public class InventoryItem
   {
       public int Id { get; set; }              // from IIdService
       public int ProductId { get; set; }       // reference by id …
       public string ProductName { get; set; } = "";  // … plus a display snapshot
       public decimal ProductPrice { get; set; }
   }
   ```
   - **The state itself has no `Id`** — it's a singleton identified by its type.
   - **Every entity inside it gets an `int Id`** (`IIdService.Next()`); never reuse it as a
     display number — add a separate `Number` field if players see one.
   - **References are ids + snapshots**, never nested objects of another state: store
     `ProductId` (nullable `int?` if optional) and the name/price shown at that moment.
     Checks look the entity up by id and compare the snapshot (see "Entities and ids" in
     [src/Game/README.md](../../../src/Game/README.md)).
   - Observable? Extend `ObservableState<I<Name>StateObserver>` (see `add-observer`) — the
     observer list is private and not serialized.
   - No `GameText` in a state: JSON reads its values back as raw elements. Save the data, build
     the text when it is shown.

2. **Create its repository** in the `GameLevel` constructor — empty, don't seed it there:
   ```csharp
   _inventoryRepository = new SingleRepository<InventoryState>();
   ```
   `StateSlot<T>` works over `ISingleRepository<T>`, so keep a collection as a list inside one
   state (as above) rather than in a `CollectionRepository`.

3. **Add a slot** to the `slots` list in `GameLevel`:
   ```csharp
   new StateSlot<InventoryState>(_inventoryRepository, () => new InventoryState()),
   // or with starting content: InventorySeed.Create  (Service/InventorySeed.cs, a static factory)
   ```
   The factory builds the fresh state for a new game. `NewGameService.Create()` runs once at
   the end of the constructor, so the repository is filled before anything reads it.
   Slot order = save file order; a save whose slots don't match (count or types) is rejected
   as a whole, so an old save can't half-load — Continue is inactive. Once players have saves
   and the format changes incompatibly (a slot added or removed, a field that can't default),
   version the file: give `SavePath` a new name (`game_v2.save`) and add the name it had to
   `OldSavePaths` in `GameLevel` — the old file and its `.tmp` are deleted at the start, the new
   version begins with New Game (see "Save version" in
   [Level/README.md](../../../src/Game/Level/README.md)).

   **Must survive New Game** (player settings, unlocks across runs)? Don't add it to the game
   `slots`; give it its own `SaveService` over its own slot and path, loaded once in the
   constructor (`Load()` or `slot.Reset()`), and let the module save through a store interface
   implemented in `Level/Adapter/` — exactly like `SettingsState` / `SettingsFileStore`.

4. **Custom field types** (not handled by System.Text.Json, e.g. `Vector2`) need a converter
   like `Vector2JsonConverter` added in `JsonConverterStateService`. Dictionaries with enum or
   int keys, nullables and `DateTime` work out of the box — the round-trip test proves it.

5. **Observable state?** Load / New Game replace state objects. The game screen is built only
   after Continue / New Game, so UIs that subscribe in `_Ready` get the right objects;
   don't add load/reset buttons to the game screen (see `add-observer`).

6. **Test**: add the type to the `Register` list and a filled instance to the round trip in
   [JsonConverterStateServiceTests](../../../tests/Game.Tests/Common/Service/JsonConverterStateServiceTests.cs)
   (real JSON — catches types that silently don't (de)serialize), and assert the fields
   that matter after `Deserialize`.

7. **The save's format and its warm-up** (see "Saves outlive the code" below): add the type to `Slots` in
   [SaveCompatibilityTests](../../../tests/Game.Tests/Level/SaveCompatibilityTests.cs), a filled sample to
   [SaveWarmUp](../../../src/Game/Level/SaveWarmUp.cs) (the same order as the slots; no empty list, nothing
   `null` — `SaveWarmUpTests` checks both), every member of its enums to
   `tests/Game.Tests/Level/Saves/enum_names.txt`, and write a new golden file with the game. Then run `verify`.

## Saves outlive the code

A file a player has is read by every later build. What the file holds:

- **Only properties with a public setter.** A get-only property is computed (`IsDone => …`) and is not written; a
  collection that carries data is `{ get; set; } = []`, never `{ get; } = []` — that one would silently not be saved.
- **Enums by name** (`"Fullscreen"`, not `1`): a member added anywhere moves no saved value; a number of an older
  file is still read. A member **renamed or removed** turns every save holding it into "no save" — so
  `enum_names.txt` lists every member of every saved enum and its lines are only added
  (`SavedEnumNames_AreOnlyAddedTo` fails on a missing line and tells to add a new one).
- **The class name** (`_cls`, without the namespace) and the property names: a rename is a format change. Two
  saved classes of one name can't be registered (`Register` throws).
- **The slot order**: a new, removed or moved slot makes every save a player has unloadable (Continue inactive).

Any such change needs a new version of `SavePath` (step 3) or code that reads the old form — and its proof:
[SaveCompatibilityTests](../../../tests/Game.Tests/Level/SaveCompatibilityTests.cs) load the golden files in
`tests/Game.Tests/Level/Saves/`, written by the game itself. A golden file is **never edited**; a format changed on
purpose gets a new file there (written by a QA scenario — "A golden save file" in the `qa-shots` skill) next to
the old one, or instead of it when no released build wrote the old form.

A loaded state need not match today's constants (a list sized by a limit that has changed since): repair it after
the load, and find an item by a search, not by an index a constant promises.

Saving can fail and never throws (`SaveService.Save()` returns `false` and keeps the reason in `LastFailure` — a
`NaN` in a `double` too; the old file stays intact). Game saves
go only through `GameLevel.SaveGame()`, which reports the failure to the player — don't call
`SaveService.Save()` from module UI.

Don't: register types by hand, add repositories to `SaveService`/`NewGameService`, or write
file I/O in a module service.
