using System;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A segmented progress bar (one rounded segment per step, as in "Steps (3/5)"): the passed steps filled yellow, the
/// current one a yellow outline filling from the left as its actions get done, the rest dark. The fill glides to its
/// new width and flashes when an action of the step is done (its done key changes — not with a slow creep of the
/// fraction); it never goes back within a step. When a step is passed, its segment fills and pulses for a moment —
/// brighter, taller, with a glow — so the progress reads as new; the first value shown doesn't pulse.
/// </summary>
public partial class StepProgress : Control
{
    private const float BarHeight = 6;
    private const float Gap = 6;
    private const double PulseSeconds = 1.8;
    private const int PulseBeats = 3;
    private const int OutlineWidth = 1;
    private const double FillSpeed = 1.5;
    private const double FlashSeconds = 0.5;

    private static readonly Color Empty = new(1, 1, 1, 0.12f);

    private int _current = -1;
    private int _total = 1;
    private double _fraction;
    private int _doneKey;
    private double _shownFraction;
    private double _pulse = -1;
    private double _flash = -1;

    public StepProgress()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(0, BarHeight + 6);
        SetProcess(false);
    }

    // current (1-based) of total, fraction (0..1) of the current step done: the steps before it are passed; a later
    // step than before pulses the one just passed. doneKey: changes when an action of the step is done (a flash).
    public void SetProgress(int current, int total, double fraction, int doneKey)
    {
        fraction = Math.Clamp(fraction, 0, 1);

        if (current != _current || total != _total)
        {
            if (_current >= 0 && current > _current)
            {
                _pulse = 0;
            }

            _current = current;
            _total = total;
            _doneKey = doneKey;
            _fraction = fraction;
            _shownFraction = fraction;
            _flash = -1;
            Animate();

            return;
        }

        if (doneKey != _doneKey && fraction >= _fraction)
        {
            _flash = 0;
        }

        _doneKey = doneKey;

        if (fraction > _fraction || _flash == 0)
        {
            _fraction = Math.Max(_fraction, fraction);
            Animate();
        }
    }

    public override void _Process(double delta)
    {
        if (_pulse >= 0)
        {
            _pulse += delta;
            _pulse = _pulse >= PulseSeconds ? -1 : _pulse;
        }

        if (_flash >= 0)
        {
            _flash += delta;
            _flash = _flash >= FlashSeconds ? -1 : _flash;
        }

        _shownFraction = Math.Min(_fraction, _shownFraction + FillSpeed * delta);
        SetProcess(_pulse >= 0 || _flash >= 0 || _shownFraction < _fraction);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var width = (Size.X - Gap * (_total - 1)) / _total;
        var top = (Size.Y - BarHeight) / 2;

        for (var index = 0; index < _total; index++)
        {
            var rect = new Rect2(index * (width + Gap), top, width, BarHeight);
            var step = index + 1;

            if (step == _current)
            {
                DrawCurrent(rect);

                continue;
            }

            var isPassed = step < _current;
            var isJustPassed = isPassed && step == _current - 1 && _pulse >= 0;
            DrawSegment(rect, isPassed ? UITheme.Highlight : Empty, isJustPassed ? Beat() : 0);
        }
    }

    private void Animate()
    {
        SetProcess(true);
        QueueRedraw();
    }

    // 0..1: a few beats fading out over the pulse.
    private float Beat()
    {
        var u = (float)(_pulse / PulseSeconds);
        var wave = 0.5f - 0.5f * Mathf.Cos(u * PulseBeats * Mathf.Tau);

        return wave * (1 - u);
    }

    // A rounded bar; a beating one is taller and lighter, with a soft glow around it.
    private void DrawSegment(Rect2 rect, Color color, float beat)
    {
        if (beat > 0)
        {
            DrawRoundedRect(rect.Grow(5 * beat), new Color(UITheme.Highlight, 0.25f * beat));
            DrawRoundedRect(rect.Grow(3 * beat), new Color(UITheme.Highlight, 0.45f * beat));
            rect = rect.Grow(1.5f * beat);
            color = color.Lerp(Colors.White, 0.65f * beat);
        }

        DrawRoundedRect(rect, color);
    }

    // The current step: the empty bar, the done part filled yellow from the left (lighter while it flashes), a
    // yellow border over it.
    private void DrawCurrent(Rect2 rect)
    {
        DrawRoundedRect(rect, Empty);

        if (_shownFraction > 0)
        {
            // Never narrower than the bar is high, so a small part still reads as a rounded pill.
            var fillWidth = Math.Max(rect.Size.Y, rect.Size.X * (float)_shownFraction);
            var flash = _flash >= 0 ? (float)(1 - _flash / FlashSeconds) : 0;
            var color = UITheme.Highlight.Lerp(Colors.White, 0.6f * flash);
            DrawRoundedRect(new Rect2(rect.Position, Math.Min(fillWidth, rect.Size.X), rect.Size.Y), color);
        }

        DrawOutline(rect);
    }

    private void DrawOutline(Rect2 rect)
    {
        var box = new StyleBoxFlat { DrawCenter = false, BorderColor = UITheme.Highlight, AntiAliasing = true };
        box.SetBorderWidthAll(OutlineWidth);
        box.SetCornerRadiusAll((int)Mathf.Ceil(rect.Size.Y / 2));
        box.Draw(GetCanvasItem(), rect);
    }

    private void DrawRoundedRect(Rect2 rect, Color color)
    {
        var box = new StyleBoxFlat { BgColor = color, AntiAliasing = true };
        box.SetCornerRadiusAll((int)Mathf.Ceil(rect.Size.Y / 2));
        box.Draw(GetCanvasItem(), rect);
    }
}
