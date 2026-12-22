using Game.Game.Common.Enum;
using System;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A pulsing yellow frame over the control a hint points at: "press here" (a step of a guide, the first thing to
/// do on a new screen). Added on demand as a child of that control; it ignores the mouse. The frame is drawn inside
/// the control, with a light fill on a button. A caption names the mouse button to press ("LMB" / "RMB", msgids its
/// label translates), placed by <see cref="PulseCaption"/>: just above a button, so it doesn't cover it, below,
/// left or right of the control when that side is free, or inside a big card at its bottom. A control that marks
/// itself (an <see cref="Outline"/> round its picture) shows only the tag, steady, without the frame.
/// </summary>
public partial class PointerPulse : Panel
{
    private const string FrameName = "PointerPulse";
    private const int CaptionFontSize = 13;
    private const double PeriodSeconds = 1.0;

    private readonly Control _host;
    private readonly Label _caption;
    private PanelContainer _tag;
    private PulseCaption _place;

    private PointerPulse(Control host, PulseCaption place)
    {
        _host = host;
        Name = FrameName;
        MouseFilter = MouseFilterEnum.Ignore;

        // A container (a card) has its own colors: only the frame, no fill.
        var fill = host is Container ? new Color(0, 0, 0, 0) : new Color(UITheme.Highlight, 0.18f);
        AddThemeStyleboxOverride("panel", UITheme.Box(fill, UITheme.Highlight, 3, 6, 0));

        _caption = UIButtons.Label("", UITheme.Background, CaptionFontSize);
        _place = place;
        _tag = Tag(_caption, place);
        AddChild(_tag);
    }

    // Shows or hides the frame on the control; `caption` is the mouse button to press ("LMB" / "RMB"), shown where
    // `place` says (it may change: an icon's tag moves when another icon comes beside it). Not framed: only the tag
    // shows, steady (the control marks itself, pulsing at its own pace).
    public static void Set(
        Control control, bool isOn, string caption, PulseCaption place = PulseCaption.Above, bool isFramed = true)
    {
        var frame = control.GetNodeOrNull<PointerPulse>(FrameName);

        if (frame == null)
        {
            if (!isOn)
            {
                return;
            }

            frame = new PointerPulse(control, place);
            control.AddChild(frame);
            frame.FitHost();
        }

        if (frame._place != place)
        {
            frame.MoveTag(place);
        }

        // A hidden node still runs _Process: the pulse stops with the frame. Its own drawing is the frame, the tag a
        // child.
        frame.Visible = isOn;
        frame.SetProcess(isOn && isFramed);
        frame.SelfModulate = isFramed ? Colors.White : Colors.Transparent;

        if (!isFramed)
        {
            frame.Modulate = Colors.White;
        }

        if (frame._caption.Text != caption)
        {
            frame._caption.Text = caption;
            frame._tag.Visible = caption != "";
        }
    }

    // Where the control's tag is on screen while it shows (to keep a card off it); null else.
    public static Rect2? TagRect(Control control)
    {
        var frame = control.GetNodeOrNull<PointerPulse>(FrameName);

        return frame != null && frame._tag.IsVisibleInTree() ? frame._tag.GetGlobalRect() : null;
    }

    public override void _Process(double delta)
    {
        var phase = Time.GetTicksMsec() / 1000.0 / PeriodSeconds * Math.Tau;
        Modulate = new Color(1, 1, 1, (float)(0.75 + 0.25 * Math.Sin(phase)));
    }

    // A new tag in the new place, the caption moved into it.
    private void MoveTag(PulseCaption place)
    {
        _place = place;
        _tag.RemoveChild(_caption);
        RemoveChild(_tag);
        _tag.QueueFree();
        _tag = Tag(_caption, place);
        _tag.Visible = _caption.Text != "";
        AddChild(_tag);
    }

    // A container lays its children out inside its margins: put the frame back over the whole control after every
    // sort. Subscribed while in the tree, so a host moved to another parent (a card moved to another row) keeps it.
    public override void _EnterTree()
    {
        if (_host is Container container)
        {
            container.SortChildren += FitHost;
        }
    }

    public override void _ExitTree()
    {
        if (_host is Container container)
        {
            container.SortChildren -= FitHost;
        }
    }

    private void FitHost()
    {
        if (_host is Container)
        {
            Position = Vector2.Zero;
            Size = _host.Size;

            return;
        }

        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    // A yellow tag saying what to press, where the place says: centered above the control unless told otherwise.
    private static PanelContainer Tag(Label caption, PulseCaption place)
    {
        var tag = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        tag.AddThemeStyleboxOverride("panel", UITheme.Box(UITheme.Highlight, UITheme.Highlight, 0, 4, 4));
        tag.AddChild(caption);

        switch (place)
        {
            case PulseCaption.Inside:
                tag.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
                tag.GrowHorizontal = GrowDirection.Both;
                tag.GrowVertical = GrowDirection.Begin;
                tag.OffsetBottom = -6;
                break;
            case PulseCaption.InsideLeft:
                tag.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
                tag.GrowHorizontal = GrowDirection.End;
                tag.GrowVertical = GrowDirection.Begin;
                tag.OffsetLeft = 6;
                tag.OffsetBottom = -6;
                break;
            case PulseCaption.Below:
                tag.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
                tag.GrowHorizontal = GrowDirection.Both;
                tag.GrowVertical = GrowDirection.End;
                tag.OffsetTop = 4;
                tag.OffsetBottom = 4;
                break;
            case PulseCaption.Right:
                tag.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight);
                tag.GrowHorizontal = GrowDirection.End;
                tag.GrowVertical = GrowDirection.Both;
                tag.OffsetLeft = 6;
                tag.OffsetRight = 6;
                break;
            case PulseCaption.Left:
                tag.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
                tag.GrowHorizontal = GrowDirection.Begin;
                tag.GrowVertical = GrowDirection.Both;
                tag.OffsetLeft = -6;
                tag.OffsetRight = -6;
                break;
            default:
                tag.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
                tag.GrowHorizontal = GrowDirection.Both;
                tag.GrowVertical = GrowDirection.Begin;
                tag.OffsetTop = -4;
                tag.OffsetBottom = -4;
                break;
        }

        return tag;
    }
}
