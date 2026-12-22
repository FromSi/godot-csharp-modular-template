using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A short text telling what just happened: it appears at a point — the pointer (<see cref="AtPointer"/>), over a
/// place or by a button (<see cref="At"/>) — in upper case with a dark outline, pops up (larger for a moment), jumps
/// up a little at once, then drifts up slowly for the rest of <see cref="Seconds"/>, fading out at the end, and frees
/// itself. It ignores the mouse and starts inside the window, a few pixels left or right of the point at random.
/// Each text lives on its own: a newer one doesn't move the older ones, it just draws over them — the pop, the jump
/// and the random shift keep every one of quick clicks in a row seen; only texts shown one after another over one
/// point on purpose (the events of one moment) stack: the newer stands centered under the older, which rises out of
/// its way as far as the window's top lets it, the newer going down by the rest (<see cref="StackUnder"/>). Texts draw
/// on a layer over everything: a screen adds one (<see cref="CreateLayer"/>) and the texts shown from inside it go with
/// it; shown from elsewhere, they get one on the window's root. The text is an English msgid (the label translates
/// it) or a text already built with <see cref="Localize.Format(string, object[])"/>; the label puts it in upper
/// case, the translations keep their case.
/// </summary>
public partial class FloatingText : Label
{
    private const string LayerName = "FloatingTexts";
    // Over the screens, their windows and dialogs.
    private const int LayerIndex = 100;
    private const double Seconds = 2;
    private const double FadeSeconds = 0.6;
    // Up at once by Jump within JumpSeconds (easing out), then by Drift over the whole time.
    private const float Jump = 8;
    private const double JumpSeconds = 0.15;
    private const float Drift = 20;
    private const float Rise = Jump + Drift;
    // Starts this much larger and shrinks to its size within PopSeconds.
    private const float PopScale = 1.3f;
    private const double PopSeconds = 0.1;
    private const float MaxShiftX = 6;
    private const int FontSize = 12;
    private const int OutlineSize = 4;
    private const float EdgeMargin = 4;

    private float _startY;
    private double _age;
    // Risen out of newer texts' way: by _lift in all, eased in from _liftFrom over JumpSeconds; the text this one was
    // stacked under (it rises on with this one).
    private float _lift;
    private float _liftFrom;
    private double _liftAge = JumpSeconds;
    private FloatingText? _above;

    private FloatingText(string text, Color color)
    {
        Text = text;
        Uppercase = true;
        MouseFilter = MouseFilterEnum.Ignore;
        HorizontalAlignment = HorizontalAlignment.Center;
        AddThemeFontSizeOverride("font_size", FontSize);
        AddThemeColorOverride("font_color", color);
        AddThemeColorOverride("font_outline_color", UITheme.Background);
        AddThemeConstantOverride("outline_size", OutlineSize);
    }

    // A screen's layer of texts: added to the screen, it is freed with it, and so are its texts.
    public static CanvasLayer CreateLayer()
    {
        return new CanvasLayer { Name = LayerName, Layer = LayerIndex };
    }

    // Right at the pointer's tip, rising from it.
    public static void AtPointer(Node source, string text, Color color)
    {
        At(source, source.GetViewport().GetMousePosition(), text, color);
    }

    // Centered on this point of the window (window coordinates), its letters standing on it: the baseline on the
    // point (upper case barely goes below it — only “$”, “,” or “Q” do).
    public static FloatingText At(Node source, Vector2 point, string text, Color color)
    {
        var layer = LayerOf(source);
        var label = new FloatingText(text, color);
        layer.AddChild(label);

        var size = label.GetCombinedMinimumSize();
        label.Size = size;
        label.PivotOffset = size / 2;
        var shift = (float)GD.RandRange(-MaxShiftX, MaxShiftX);
        var ascent = label.GetThemeFont("font").GetAscent(FontSize);
        var position = new Vector2(point.X - size.X / 2 + shift, point.Y - ascent);
        label.Position = Inside(position, size, layer.GetViewport());
        label._startY = label.Position.Y;
        label.Animate();

        return label;
    }

    // Just shown where the older text was (over the same thing; this one's point may be higher — a thing that grew):
    // it stands centered under it (two lines of one message, not shifted at random). The older ones rise until the
    // older's bottom clears this one's top once both have jumped (from then on they drift up alike, so they stay
    // apart) — as far as the window's top lets them by the end of their rise; this one goes down by the rest.
    public void StackUnder(FloatingText older)
    {
        var centered = new Vector2(older.Position.X + (older.Size.X - Size.X) / 2, Position.Y);
        Position = Inside(centered, Size, GetViewport());
        _above = older;
        var overlap = older.SettledTop + older.Size.Y - SettledTop;
        var rise = Mathf.Min(overlap, older.Headroom());
        older.RiseBy(rise);

        if (overlap > rise)
        {
            _startY += overlap - rise;
            Animate();
        }
    }

    // How much higher it can still rise without leaving the window by the end of its rise, the texts above it rising
    // with it (the gap to the one above taken first).
    private float Headroom()
    {
        var own = _startY - Rise - EdgeMargin - _lift;

        if (_above == null || !IsInstanceValid(_above))
        {
            return Mathf.Max(0, own);
        }

        var gap = Mathf.Max(0, SettledTop - (_above.SettledTop + _above.Size.Y));

        return Mathf.Max(0, Mathf.Min(own, gap + _above.Headroom()));
    }

    // Rises this much more (easing in, like the jump); the text above it rises on with it as far as they'd overlap.
    private void RiseBy(float amount)
    {
        if (amount <= 0)
        {
            return;
        }

        _liftFrom = Lift;
        _lift += amount;
        _liftAge = 0;

        if (_above != null && IsInstanceValid(_above))
        {
            var overlap = _above.SettledTop + _above.Size.Y - SettledTop;
            _above.RiseBy(Mathf.Min(overlap, _above.Headroom()));
        }
    }

    // Its top after its jump and its lifts, without the drift still to come (the same for every text from now on).
    private float SettledTop => _startY - Jump - Drift * (float)(_age / Seconds) - _lift;

    public override void _Process(double delta)
    {
        _age += delta;
        _liftAge += delta;

        if (_age >= Seconds)
        {
            QueueFree();

            return;
        }

        Animate();
    }

    // How far it has risen out of newer texts' way by now (easing out, like the jump).
    private float Lift => Mathf.Lerp(_liftFrom, _lift, (float)EaseOut(_liftAge / JumpSeconds));

    // Where the text is, how large and how faded at its age.
    private void Animate()
    {
        var jump = EaseOut(_age / JumpSeconds);
        Position = new Vector2(Position.X, _startY - Jump * (float)jump - Drift * (float)(_age / Seconds) - Lift);
        Scale = Vector2.One * Mathf.Lerp(PopScale, 1, (float)Mathf.Min(_age / PopSeconds, 1));
        var fade = (_age - (Seconds - FadeSeconds)) / FadeSeconds;
        Modulate = new Color(1, 1, 1, 1 - (float)Mathf.Clamp(fade, 0, 1));
    }

    private static double EaseOut(double share)
    {
        return 1 - Mathf.Pow(1 - Mathf.Min(share, 1), 2);
    }

    // The layer of the nearest screen up from the source that has one, else the window's own (made the first time).
    private static CanvasLayer LayerOf(Node source)
    {
        for (var node = source; node != null; node = node.GetParent())
        {
            if (node.GetNodeOrNull<CanvasLayer>(LayerName) is { } layer)
            {
                return layer;
            }
        }

        var own = CreateLayer();
        source.GetTree().Root.AddChild(own);

        return own;
    }

    // Inside the window with room above to rise.
    private static Vector2 Inside(Vector2 position, Vector2 size, Viewport viewport)
    {
        var window = viewport.GetVisibleRect().Size;
        var top = EdgeMargin + Rise;
        var x = Mathf.Clamp(position.X, EdgeMargin, Mathf.Max(EdgeMargin, window.X - size.X - EdgeMargin));
        var y = Mathf.Clamp(position.Y, top, Mathf.Max(top, window.Y - size.Y - EdgeMargin));

        return new Vector2(x, y);
    }
}
