using Game.Game.Common.Domain.Observer;
using Game.Game.Common.UI;
using Game.Game.Example.Domain.Observer;
using Game.Game.Example.Service;
using Game.Game.Example.UI.Observer;
using System.Linq;
using Godot;

namespace Game.Game.Example.UI;

/// <summary>
/// Example screen. Demonstrates three things: the save system, the observer pattern
/// (state → UI), and UI → Level notifications.
///
/// Type a number, press <c>Random</c> to fill it and <c>Save</c> to persist. Feature actions
/// call the services directly; saving and navigation (<c>Save</c>, <c>Menu</c>) are raised to the
/// level via <see cref="IExampleUIObserver"/>, which reports the result back through
/// <see cref="ShowSaveResult"/> — the UI holds no navigation or save logic. The field, the
/// "Current value" label and the line under it (when the note last changed) are driven by
/// <see cref="INoteStateObserver.OnTextChanged"/>.
///
/// Texts are English, translated via <c>locale/ru.po</c>: plain control texts by Godot itself; a
/// text with values goes through <see cref="Localize"/> (never <c>$"..."</c>) — "Current value" is
/// built here from a template and a value, the line under it comes from the service as a
/// <see cref="Common.Domain.GameText"/>. The value is a <see cref="FitLabel"/>: a long number
/// shrinks instead of widening the column; the status line under the buttons wraps. The look is the shared one:
/// <see cref="UITheme.Create"/> on the root (its stock buttons, the field, the labels) over
/// <see cref="UITheme.Background"/>.
///
/// Load / New Game live in the main menu: the screen hosting this UI is created after them, so
/// <see cref="_Ready"/> subscribes to the current state once — no re-subscribing on load.
/// </summary>
public partial class ExampleUI : Control, INoteStateObserver
{
    private const int ValueFontSize = 16;
    private const int SmallestValueFontSize = 10;
    private const int StatusLines = 2;

    private readonly INoteService _noteService;

    // UI is the publisher here; the level subscribes. It's a Node, so it can't extend
    // Common's ObservableState<T> — it keeps an ObserverList<T>, like GameLevel does for ILevelObserver.
    private readonly ObserverList<IExampleUIObserver> _observers = new();

    private FitLabel _valueLabel = null!;
    private Label _changeLabel = null!;
    private LineEdit _input = null!;
    private Label _status = null!;

    public ExampleUI(INoteService noteService)
    {
        _noteService = noteService;
    }

    public void AddObserver(IExampleUIObserver observer)
    {
        _observers.Add(observer);
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = UITheme.Create();

        var background = new ColorRect { Color = UITheme.Background };
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(background);

        // CenterContainer keeps the whole column centered on screen at any resolution.
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var box = new VBoxContainer { CustomMinimumSize = new Vector2(360, 0) };
        box.AddThemeConstantOverride("separation", 12);
        center.AddChild(box);

        box.AddChild(new Label
        {
            Text = "Save + observer demo",
            HorizontalAlignment = HorizontalAlignment.Center,
        });

        // Reflect the state; updated via OnTextChanged (the observer callback). The value never widens the column:
        // its font shrinks until the text fits.
        _valueLabel = new FitLabel("", UITheme.Text, ValueFontSize, SmallestValueFontSize)
        {
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        box.AddChild(_valueLabel);

        _changeLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        box.AddChild(_changeLabel);

        // The right-click menu (Cut, Copy, Paste…) is Godot's own English text, not in ru.po — off;
        // its keyboard shortcuts (Ctrl+C / Ctrl+V / Ctrl+Z) still work.
        _input = new LineEdit
        {
            PlaceholderText = "Digits only…",
            VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.Number,
            ContextMenuEnabled = false,
        };
        _input.TextChanged += OnInputChanged; // keep the field numeric
        box.AddChild(_input);

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        box.AddChild(buttons);

        buttons.AddChild(MakeButton("Random", OnRandomPressed));
        buttons.AddChild(MakeButton("Save", OnSavePressed));
        buttons.AddChild(MakeButton("Menu", OnMenuPressed));

        // A status longer than the column wraps; the room for its lines is kept, so the column never jumps.
        _status = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        box.AddChild(_status);
        _status.CustomMinimumSize = new Vector2(
            0, StatusLines * _status.GetLineHeight() + _status.GetThemeConstant("line_spacing"));

        _noteService.Subscribe(this);
        Render(_noteService.Get());
    }

    // The screen is freed on the way back to the menu; don't leave a dead observer on the state.
    public override void _ExitTree()
    {
        _noteService.Unsubscribe(this);
    }

    private static Button MakeButton(string text, System.Action onPressed)
    {
        var button = new Button { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        button.Pressed += onPressed;

        return button;
    }

    // LineEdit has no built-in numeric-only mode, so strip non-digits as the user types.
    private void OnInputChanged(string newText)
    {
        var digits = new string(newText.Where(char.IsDigit).ToArray());

        if (digits == newText)
        {
            return;
        }

        var caret = _input.CaretColumn - (newText.Length - digits.Length);
        _input.Text = digits;
        _input.CaretColumn = Mathf.Clamp(caret, 0, digits.Length);
    }

    private void OnRandomPressed()
    {
        _input.Text = _noteService.RandomNumber().ToString();
        _status.Text = "Random number generated. Press Save to store it.";
    }

    private void OnSavePressed()
    {
        _noteService.SetText(_input.Text);

        _observers.Notify(observer => observer.OnSaveRequested());
    }

    // Called by the level after every save (button, Esc): "Saved", or a warning that stays until
    // the next good save.
    public void ShowSaveResult(bool isSaved)
    {
        _status.Text = isSaved ? "Saved" : "Could not save the game";
        _status.Modulate = isSaved ? Colors.White : UITheme.Error;
    }

    private void OnMenuPressed()
    {
        // Navigation is the level's job: report the intent, let it decide.
        _observers.Notify(observer => observer.OnMenuRequested());
    }

    // INoteStateObserver — called by the state whenever its text changes.
    public void OnTextChanged(string text)
    {
        Render(text);
    }

    // Whole sentences with places for the values, so a translation can reorder them: one template is written here,
    // the other comes from the service with its values.
    private void Render(string text)
    {
        _valueLabel.ShowText(Localize.Format("Current value: {0}", text));
        _changeLabel.Text = Localize.Format(_noteService.GetChangeText());
        _input.Text = text; // reflect loaded/changed state in the field
    }
}
