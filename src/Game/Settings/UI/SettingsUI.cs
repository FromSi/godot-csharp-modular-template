using Game.Game.Common.Domain.Observer;
using Game.Game.Common.UI;
using Game.Game.Settings.Domain;
using Game.Game.Settings.Domain.Observer;
using Game.Game.Settings.Enum;
using Game.Game.Settings.Service;
using Game.Game.Settings.UI.Observer;
using System.Collections.Generic;
using Godot;

namespace Game.Game.Settings.UI;

/// <summary>
/// Settings screen in the shared window frame (<see cref="UIModal"/>, <see cref="UITheme"/>): the display mode,
/// the window resolution (inactive in fullscreen) and the language, each applied and saved as soon as it is
/// picked. "Close", Esc or a click past the window is raised to the level via <see cref="ISettingsUIObserver"/>.
/// Watches the settings, so F11 / Alt+Enter pressed while it is open shows up at once. Its texts
/// are plain control texts, so Godot re-translates them the moment a language is picked. Run inside
/// the editor's Game tab, the window can't change: both of its drop-downs are inactive and a note says why.
/// </summary>
public partial class SettingsUI : Control, ISettingsStateObserver
{
    private readonly ISettingsService _settingsService;
    private readonly ObserverList<ISettingsUIObserver> _observers = new();

    private OptionButton _displayMode = null!;
    private OptionButton _resolution = null!;
    private OptionButton _language = null!;
    private Label _embeddedNote = null!;
    private IReadOnlyList<Resolution> _resolutions = [];

    public SettingsUI(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public void AddObserver(ISettingsUIObserver observer)
    {
        _observers.Add(observer);
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        Theme = UITheme.Create();
        var box = UIModal.Build(this, new Vector2(480, 0), Close);
        UIModal.Header(box, "Settings", Close);

        _displayMode = AddRow(box, "Display mode");
        _displayMode.ItemSelected += OnDisplayModeSelected;
        _resolution = AddRow(box, "Resolution");
        _resolution.ItemSelected += OnResolutionSelected;
        _language = AddRow(box, "Language");
        _language.ItemSelected += OnLanguageSelected;

        _embeddedNote = new Label
        {
            Text = "The game runs inside the editor (the Game tab): display mode and resolution don't change there. "
                + "Run the game on its own or turn off “Embed Game on Next Play” in the Game tab.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Modulate = new Color(1, 0.8f, 0.4f),
        };
        box.AddChild(_embeddedNote);

        Refresh();
        _settingsService.Subscribe(this);
    }

    public override void _ExitTree()
    {
        _settingsService.Unsubscribe(this);
    }

    // ISettingsStateObserver
    public void OnSettingsChanged(SettingsState settings)
    {
        Refresh();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && @event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Close();
        }
    }

    // Shows the saved choices (call when opening).
    public void Refresh()
    {
        var screen = GameWindow.Screen(GetWindow());

        _resolutions = _settingsService.GetResolutions(screen);
        Fill(_displayMode, _settingsService.GetDisplayModes(), _settingsService.GetDisplayMode());
        Fill(_resolution, _resolutions, _settingsService.GetResolution(screen));
        Fill(_language, _settingsService.GetLanguages(), _settingsService.GetLanguage());
        // The editor's Game tab ignores window mode and size; say so instead of silently doing nothing.
        var isEmbedded = GameWindow.IsEmbedded();
        _embeddedNote.Visible = isEmbedded;
        _displayMode.Disabled = isEmbedded;
        _resolution.Disabled = isEmbedded || _settingsService.GetDisplayMode() == DisplayMode.Fullscreen;
    }

    private static OptionButton AddRow(VBoxContainer box, string text)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        box.AddChild(row);
        row.AddChild(new Label { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill });

        var options = new OptionButton { CustomMinimumSize = new Vector2(180, 0) };
        row.AddChild(options);

        return options;
    }

    private static void Fill<T>(OptionButton options, IReadOnlyList<T> items, T current)
    {
        options.Clear();

        for (var i = 0; i < items.Count; i++)
        {
            options.AddItem(items[i]!.ToString(), i);

            if (Equals(items[i], current))
            {
                options.Selected = i;
            }
        }
    }

    private void OnDisplayModeSelected(long index)
    {
        if (_settingsService.SetDisplayMode(_settingsService.GetDisplayModes()[(int)index]))
        {
            GameWindow.Apply(GetWindow(), _settingsService);
        }
    }

    private void OnResolutionSelected(long index)
    {
        if (_settingsService.SetResolution(_resolutions[(int)index]))
        {
            GameWindow.Apply(GetWindow(), _settingsService);
        }
    }

    private void OnLanguageSelected(long index)
    {
        var language = _settingsService.GetLanguages()[(int)index];

        if (_settingsService.SetLanguage(language))
        {
            GameLanguage.Apply(language);
        }
    }

    private void Close()
    {
        _observers.Notify(observer => observer.OnSettingsClosed());
    }
}
