using Game.Game.Common.Domain;
using Game.Game.Common.Domain.Observer;
using Game.Game.Common.Repository;
using Game.Game.Common.Service;
using Game.Game.Common.Service.FileHandler;
using Game.Game.Common.Service.JsonConverter;
using Game.Game.Common.UI;
using Game.Game.Example.Domain;
using Game.Game.Example.Service;
using Game.Game.Example.UI.Factory;
using Game.Game.Level.Adapter;
using Game.Game.Level.Observer;
using Game.Game.MainMenu.UI.Factory;
using Game.Game.Settings.Domain;
using Game.Game.Settings.Service;
using Game.Game.Settings.UI;
using Game.Game.Settings.UI.Factory;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Game.Game.Level;

/// <summary>
/// Root node of the main scene and the composition root of the project.
/// Everything is wired here by hand: shared infrastructure from <c>Common</c>,
/// per-module services/factories, and the level screens that observe level changes.
///
/// The game starts on the main menu. The game screen is built when the player continues a save
/// or starts a new game (so its UIs subscribe to the loaded / fresh states) and dropped when they
/// return to the menu. Every persistent state is an <see cref="IStateSlot"/>: listed once, it is
/// saved, loaded, reset on a new game and registered for JSON automatically. A failed save is
/// logged and shown to the player (<see cref="IsLastSaveFailed"/>). Settings live in a file of
/// their own, so New Game never resets them; their window mode, size and language are applied
/// before any screen is built.
/// </summary>
public partial class GameLevel : Node, IGameLevel
{
    public Enum.Level CurrentLevel { get; private set; } = Enum.Level.MainMenu;
    public Enum.Level PreviousLevel { get; private set; } = Enum.Level.MainMenu;

    private readonly ObserverList<ILevelObserver> _observers = new();

    // --- Shared infrastructure (Common). Reusable across any project. ---
    private readonly IOsService _osService;
    private readonly IRandomGeneratorService _randomGeneratorService;
    private readonly IClockService _clockService;
    private readonly IJsonConverterStateService _jsonConverterStateService;
    private readonly IJsonStateFileHandlerService _fileHandlerService;

    private readonly ISingleRepository<IdState> _idRepository;
    private readonly IIdService _idService;

    // Central persistence & reset over every state slot. When a change makes the saves players have unreadable or
    // unplayable, give the file a new name (game_v2.save) and add the name it had to OldSavePaths: Continue reads
    // only SavePath, and the files nothing reads any more are deleted at the start.
    private const string SavePath = "user://saves/game.save";
    private static readonly string[] OldSavePaths = [];
    private readonly SaveService _saveService;
    private readonly NewGameService _newGameService;
    private readonly MainMenuUIFactory _mainMenuUiFactory;

    // --- Settings module: player settings in their own file (not reset by New Game). ---
    private const string SettingsPath = "user://settings.json";
    private readonly ISingleRepository<SettingsState> _settingsRepository;
    private readonly ISettingsService _settingsService;
    private readonly SettingsUIFactory _settingsUiFactory;

    private CanvasLayer _canvasLayer = null!;
    private ExampleLevel? _gameScreen;

    // --- Example module. A self-contained feature; delete or copy as a starting point. ---
    private readonly ISingleRepository<NoteState> _noteRepository;
    private readonly INoteService _noteService;
    private readonly ExampleUIFactory _exampleUiFactory;

    public GameLevel()
    {
        ProcessMode = ProcessModeEnum.Always;

        _osService = new OsService();
        var fileSystemService = new GodotFileSystemService();

        _jsonConverterStateService = new JsonConverterStateService();

        _fileHandlerService = new JsonStateFileHandlerService(
            _osService,
            fileSystemService,
            _jsonConverterStateService
        );

        _randomGeneratorService = new RandomGeneratorService();
        _clockService = new ClockService();

        // Repositories start empty; NewGameService fills them (see the end of the constructor).
        _idRepository = new SingleRepository<IdState>();
        _idService = new IdService(_idRepository);

        // Per-module wiring order: State → Repository → Service → Factory.
        _noteRepository = new SingleRepository<NoteState>();
        _noteService = new NoteService(_noteRepository, _randomGeneratorService, _clockService);

        // Everything that is saved: one slot per state (order = save file order).
        var slots = new List<IStateSlot>
        {
            new StateSlot<IdState>(_idRepository, () => new IdState()),
            new StateSlot<NoteState>(_noteRepository, () => new NoteState()),
        };

        foreach (var slot in slots)
        {
            _jsonConverterStateService.Register(slot.StateType);
        }

        DeleteOldSaves();
        _saveService = new SaveService(SavePath, _fileHandlerService, slots);
        _newGameService = new NewGameService(slots);
        _newGameService.Create();

        // Settings: one slot in a file of its own, loaded once (fresh when there is none yet).
        _settingsRepository = new SingleRepository<SettingsState>();
        var settingsSlot = new StateSlot<SettingsState>(_settingsRepository, () => new SettingsState());
        _jsonConverterStateService.Register(settingsSlot.StateType);
        var settingsSaveService = new SaveService(SettingsPath, _fileHandlerService, [settingsSlot]);

        if (!settingsSaveService.Load())
        {
            settingsSlot.Reset();
        }

        _settingsService = new SettingsService(
            _settingsRepository,
            new SettingsFileStore(settingsSaveService, message => GD.PushError(message))
        );
        _settingsUiFactory = new SettingsUIFactory(_settingsService);

        _mainMenuUiFactory = new MainMenuUIFactory(_saveService);
        _exampleUiFactory = new ExampleUIFactory(_noteService);
    }

    public override void _Ready()
    {
        GameWindow.Apply(GetWindow(), _settingsService);
        GameLanguage.Apply(_settingsService.GetLanguage());
        AddChild(_settingsUiFactory.CreateDisplayModeHotkey());

        _canvasLayer = new CanvasLayer { Layer = 99 };
        AddChild(_canvasLayer);

        var quitLevel = new QuitLevel(this);
        _observers.Add(quitLevel);
        _canvasLayer.AddChild(quitLevel);

        var mainMenuLevel = new MainMenuLevel(this, _mainMenuUiFactory, _settingsUiFactory);
        _observers.Add(mainMenuLevel);
        _canvasLayer.AddChild(mainMenuLevel);

        OpenLevel(Enum.Level.MainMenu);

        // A save that is there and does not load (damaged, written by a newer build with names this one does not
        // know) shows only as an inactive Continue: the log says that it was not simply missing.
        if (_fileHandlerService.Exists(SavePath) && !_saveService.CanLoad())
        {
            GD.PushWarning($"The save file {SavePath} is there but does not load");
        }

        // While the menu is up, what would be a pause at its first use in the game: the save's JSON is prepared and
        // the game's code is compiled, both on worker threads. A widget with a shader of its own is shown once under
        // the menu here too (Outline.WarmUp(this), Backdrop.WarmUp(this)) — by the game that draws it.
        Task.Run(() => SaveWarmUp.Run(_jsonConverterStateService));

        // Desktop only: that compiling ahead runs none of the game's code is checked on the desktop runtime, not on
        // the phones' one.
        if (OS.HasFeature("pc"))
        {
            Task.Run(() => CodeWarmUp.Run(typeof(GameLevel).Assembly));
        }

        RunQaScenario();
    }

    // A QA run's scenario: implemented by a second file of this class that exists only during such a run
    // (tools/qa/shots.sh, the qa-shots skill). Without it the compiler drops the call above: no code in the game.
    partial void RunQaScenario();

    public bool ContinueGame()
    {
        if (!_saveService.Load())
        {
            return false;
        }

        // What is played from here is what the file holds: an earlier failed save is over.
        IsLastSaveFailed = false;
        EnterGame();

        return true;
    }

    public void StartNewGame()
    {
        _newGameService.Create();
        EnterGame();
    }

    public bool IsLastSaveFailed { get; private set; }

    public bool SaveGame()
    {
        var isSaved = _saveService.Save();

        IsLastSaveFailed = !isSaved;
        _gameScreen?.ShowSaveResult(isSaved);

        if (!isSaved)
        {
            GD.PushError($"Could not write the save file {SavePath}: {_saveService.LastFailure}");
        }

        return isSaved;
    }

    // The saves of older formats and the temporary file of a failed write of each, if still there: removed once, a
    // failure only logged (none is ever read).
    private static void DeleteOldSaves()
    {
        foreach (var oldPath in OldSavePaths)
        {
            DeleteFile(oldPath);
            DeleteFile(oldPath + ".tmp");
        }
    }

    private static void DeleteFile(string path)
    {
        if (!FileAccess.FileExists(path))
        {
            return;
        }

        var error = DirAccess.RemoveAbsolute(path);

        if (error != Error.Ok)
        {
            GD.PushWarning($"Could not delete the old save file {path}: {error}");
        }
    }

    public bool ReturnToMenu()
    {
        if (!SaveGame())
        {
            return false;
        }

        LeaveToMenu();

        return true;
    }

    public void LeaveToMenu()
    {
        OpenLevel(Enum.Level.MainMenu);
        DropGameScreen();
    }

    private void DropGameScreen()
    {
        if (_gameScreen == null)
        {
            return;
        }

        // Out of the tree at once: the old screen must not run a frame against the next game's states.
        _observers.Remove(_gameScreen);
        _canvasLayer.RemoveChild(_gameScreen);
        _gameScreen.QueueFree();
        _gameScreen = null;
    }

    // Closing the window while playing keeps the progress (a failure is only logged — the game is closing).
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && CurrentLevel == Enum.Level.Main)
        {
            SaveGame();
        }
    }

    // The game is closing, whichever way (Quit, the window closed, --quit-after): the loads requested ahead but never
    // taken are taken (Godot drops them unfreed — "ObjectDB instances were leaked at exit"), and the C# wrappers
    // already dropped (style boxes, timers, tweens) are finalized now, while Godot's C# still runs: one finalized
    // during its shutdown leaks its object ("Leaked unsafe reference") or trips the FATAL on script_bindings.
    public override void _ExitTree()
    {
        ArtLoader.ReleaseAll();
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    // Built on every entry, after the states were loaded / reset, so its UIs subscribe to the
    // current state objects (Load / New Game replace them).
    private void EnterGame()
    {
        DropGameScreen();
        _gameScreen = new ExampleLevel(this, _exampleUiFactory);
        _observers.Add(_gameScreen);
        _canvasLayer.AddChild(_gameScreen);

        OpenLevel(Enum.Level.Main);
    }

    public void OpenLevel(Enum.Level level)
    {
        var oldLevel = CurrentLevel;

        CurrentLevel = level;
        PreviousLevel = oldLevel;

        Notify(level, oldLevel);
    }

    public void OpenPreviousLevel()
    {
        var newLevel = PreviousLevel;
        var oldLevel = CurrentLevel;

        CurrentLevel = newLevel;
        PreviousLevel = oldLevel;

        Notify(newLevel, oldLevel);
    }

    private void Notify(Enum.Level newLevel, Enum.Level oldLevel)
    {
        _observers.Notify(observer => observer.OnLevelOppened(newLevel, oldLevel));
    }
}
