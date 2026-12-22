using Game.Game.Common.Enum;
using System;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// An outline round a picture's opaque parts (<see cref="OutlineStyle"/>), found on the GPU from its transparency: any
/// picture, as it grows or changes, with nothing drawn by hand. Drawn over its parent, the host, which paints its
/// picture once more into it (the paint callback); the ring lies only outside the picture. The ring is baked when shown
/// and when the picture changes (<see cref="Redraw"/>), moves on screen or grows: a <see cref="SubViewport"/> renders
/// the copy as a mask (only what is at least about half opaque: a translucent shadow is not the object, nor is a stray
/// speck) in a <see cref="CanvasGroup"/>, whose shader measures each pixel's distance to the mask; a node over the
/// whole viewport finds from those distances the room round each pixel, another writes the ring — the line, the glow
/// fading out beyond it and where along the outline the pixel lies, for the dashes. A small hole of the picture
/// (between its parts) gets a ring as faint as the hole is small, none when it is tiny; a narrow gap one as faint as
/// the gap is narrow, fading out where it narrows. Every frame only that texture is drawn, the pulse or the march
/// computed from it, so an outline costs about one quad a frame (and a bake a frame while its picture animates: a
/// bounce, a fade). Sizes are in the UI's units, whatever the host's own scale: alike at any resolution and as thick on
/// a card drawn smaller. With no style (None) it holds nothing; while its host is hidden it doesn't bake.
/// </summary>
public partial class Outline : Node2D
{
    // The line, the glow beyond it and a dash with its gap, in the UI's units (a unit is 2.5 screen pixels in a
    // 3200 × 1800 window, 1.5 at 1080p).
    private const float LineWidth = 1.6f;
    private const float GlowWidth = 4f;
    private const float DashPeriod = 8f;

    // A hole or a gap in the picture this narrow (the UI's units) gets no ring, one this wide all of it; between, the
    // ring is as faint as the gap is narrow. The way out of a gap is followed at most half again as far as the middle
    // of a wide one.
    private const float NarrowGap = 4f;
    private const float WideGap = 8f;
    private const float RoomSearch = 1.5f;

    // The line is never thinner than this many screen pixels (720p).
    private const float ThinnestLine = 2f;

    // The rings of samples are about this many screen pixels apart; no more of them than the most.
    private const float RingStep = 1.25f;
    private const int MostRings = 24;

    // The baker's size goes in steps of this many pixels: a box changing every frame (a bounce) seldom asks for a new
    // texture.
    private const int SizeStep = 32;

    // How many drawn frames the warm-up's outline lives (WarmUp): baked and shown in the first, then freed.
    private const int WarmUpFrames = 10;

    // Paints the copy white where the picture is at least about half opaque, clear elsewhere. A speck is not the
    // picture: a texel counts only with at least three such texels in the five by five round it (stray dots of ink
    // a few texels off the picture would get rings of their own).
    private const string MaskCode = """
        shader_type canvas_item;
        render_mode unshaded;

        void fragment() {
            vec2 texel = floor(UV / TEXTURE_PIXEL_SIZE);
            float near = 0.0;

            for (int y = -2; y <= 2; y++) {
                for (int x = -2; x <= 2; x++) {
                    vec2 center = (texel + vec2(float(x), float(y)) + 0.5) * TEXTURE_PIXEL_SIZE;
                    near += step(0.45, textureLod(TEXTURE, center, 0.0).a);
                }
            }

            COLOR = vec4(1.0, 1.0, 1.0, smoothstep(0.45, 0.7, COLOR.a) * step(2.5, near));
        }
        """;

    // Measures how far the mask the group rendered (its children only) is from each pixel: the first ring of samples
    // round the pixel that meets it (24 directions, every other ring turned half a step), refined between that ring
    // and the one before. Writes red how near it is (one on the mask, none from reach on), green the mask. Every pass
    // writes opaque pixels and hands on what it found in red, green and blue only: copied to the back buffer for the
    // next pass, alpha is lost (the Forward+ and Mobile renderers make the copy opaque).
    private const string DistanceCode = """
        shader_type canvas_item;
        render_mode unshaded;

        uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear;
        uniform float reach = 15.0;
        uniform int rings = 12;

        const int DIRECTIONS = 24;

        float mask(vec2 uv) {
            return textureLod(screen_texture, uv, 0.0).a;
        }

        void fragment() {
            float own = mask(SCREEN_UV);
            float spacing = reach / float(rings);
            float away = own >= 0.5 ? 0.0 : reach;
            float before = own;

            for (int ring = 1; ring <= rings && own < 0.5; ring++) {
                float radius = spacing * float(ring);
                float turn = 0.5 * float(ring % 2);
                float most = 0.0;

                for (int i = 0; i < DIRECTIONS; i++) {
                    float angle = TAU * (float(i) + turn) / float(DIRECTIONS);
                    most = max(most, mask(SCREEN_UV + vec2(cos(angle), sin(angle)) * radius * SCREEN_PIXEL_SIZE));
                }

                if (most >= 0.5) {
                    away = radius - spacing * (most - 0.5) / max(most - before, 0.001);
                    break;
                }

                before = most;
            }

            COLOR = vec4(1.0 - away / reach, own, 0.0, 1.0);
        }
        """;

    // Reads those distances (copied to the back buffer) and adds blue: how strong the ring is at the pixel, by the room
    // it has. That is the farthest from the picture it gets going a pixel at a time away from it, up the distances'
    // slope, keeping half its heading (steps at most): to the middle of a hole, out of a gap open to the outside, along
    // a gap's middle to where it widens. Turned straight back (across a gap's middle, square to it), the way goes along
    // the middle, to the side more open as far as the steps left reach; it ends where the slope is flat. The distances,
    // a pixel apart, miss a hole's middle by about half a pixel and a gap's by about a quarter, on average: the room is
    // counted a quarter of a pixel more. No ring where the room is narrow at most, all of it from wide on, between as
    // faint as the room is small.
    private const string RoomCode = """
        shader_type canvas_item;
        render_mode unshaded;

        uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear;
        uniform float reach = 15.0;
        uniform float narrow = 5.0;
        uniform float wide = 10.0;
        uniform int steps = 15;

        float distance_at(vec2 uv) {
            return (1.0 - textureLod(screen_texture, uv, 0.0).r) * reach;
        }

        vec2 slope(vec2 uv, vec2 pixel) {
            vec2 x = vec2(pixel.x, 0.0);
            vec2 y = vec2(0.0, pixel.y);
            return vec2(distance_at(uv + x) - distance_at(uv - x), distance_at(uv + y) - distance_at(uv - y));
        }

        vec2 turned(vec2 heading, vec2 way, vec2 uv, vec2 ahead) {
            vec2 turn = way + heading;

            if (length(turn) >= 0.1) {
                return normalize(turn);
            }

            vec2 side = vec2(-heading.y, heading.x);
            return distance_at(uv + side * ahead) >= distance_at(uv - side * ahead) ? side : -side;
        }

        void fragment() {
            vec4 here = textureLod(screen_texture, SCREEN_UV, 0.0);
            float room = (1.0 - here.r) * reach;
            vec2 outward = slope(SCREEN_UV, SCREEN_PIXEL_SIZE);

            if (room < wide && here.g < 0.999 && length(outward) > 0.001) {
                vec2 uv = SCREEN_UV;
                vec2 heading = normalize(outward);

                for (int k = 0; k < steps && room < wide; k++) {
                    uv += heading * SCREEN_PIXEL_SIZE;
                    room = max(room, distance_at(uv));
                    vec2 way = slope(uv, SCREEN_PIXEL_SIZE);

                    if (length(way) <= 0.001) {
                        break;
                    }

                    heading = turned(heading, normalize(way), uv, float(steps - k) * SCREEN_PIXEL_SIZE);
                }
            }

            COLOR = vec4(here.rg, smoothstep(narrow, wide, room + 0.25), 1.0);
        }
        """;

    // Reads them (copied again) and writes the ring outside the picture, as it is shown: red the line, green the glow
    // fading out beyond it, blue the phase of the dashes. How strong it is: evened out over the ring's pixels in the
    // three by three round each, so where it changes it changes over a few pixels, not at a seam, and the room's small
    // errors along a gap don't stripe it. The phase goes clockwise along the outline (the screen's y points down),
    // counted from the host's origin, so the dashes stay put when the box grows: along x on a lying stretch, along y on
    // a standing one, the side told by the slope; the dashes break where the two meet.
    private const string RingCode = """
        shader_type canvas_item;
        render_mode unshaded;

        uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_nearest;
        uniform float line_width = 4.0;
        uniform float glow_width = 10.0;
        uniform float dash_period = 20.0;
        uniform float reach = 15.0;
        uniform vec2 origin = vec2(0.0);

        float distance_at(vec2 uv) {
            return (1.0 - textureLod(screen_texture, uv, 0.0).r) * reach;
        }

        float strength(vec2 uv, vec2 pixel) {
            float sum = 0.0;
            float count = 0.0;

            for (int y = -1; y <= 1; y++) {
                for (int x = -1; x <= 1; x++) {
                    vec4 near = textureLod(screen_texture, uv + vec2(float(x), float(y)) * pixel, 0.0);
                    float ring = step(near.g, 0.999) * step((1.0 - near.r) * reach, line_width + glow_width);
                    sum += near.b * ring;
                    count += ring;
                }
            }

            return count > 0.0 ? sum / count : 0.0;
        }

        void fragment() {
            vec4 here = textureLod(screen_texture, SCREEN_UV, 0.0);
            float away = (1.0 - here.r) * reach;
            float shown = (1.0 - here.g) * strength(SCREEN_UV, SCREEN_PIXEL_SIZE);
            float fade = 1.0 - clamp((away - line_width) / glow_width, 0.0, 1.0);
            vec2 x = vec2(SCREEN_PIXEL_SIZE.x, 0.0);
            vec2 y = vec2(0.0, SCREEN_PIXEL_SIZE.y);
            vec2 along = vec2(distance_at(SCREEN_UV - y) - distance_at(SCREEN_UV + y),
                distance_at(SCREEN_UV + x) - distance_at(SCREEN_UV - x));
            vec2 at = FRAGCOORD.xy - origin;
            float position = abs(along.x) >= abs(along.y) ? sign(along.x) * at.x : sign(along.y) * at.y;
            float line = clamp(line_width + 0.5 - away, 0.0, 1.0);
            COLOR = vec4(line * shown, fade * fade * shown, fract(position / dash_period), 1.0);
        }
        """;

    // Shows the baked ring. The pulse: the line with its glow dims to a fifth and back every two seconds. The march:
    // the line cut into dashes going round slowly, no glow. Tinted as the outline and its parents are (Modulate).
    private const string ShowCode = """
        shader_type canvas_item;
        render_mode unshaded;

        uniform vec4 line_color : source_color = vec4(1.0);
        uniform bool dashed = false;

        varying vec4 tint;

        void vertex() {
            tint = COLOR;
        }

        void fragment() {
            vec4 ring = texture(TEXTURE, UV);
            float alpha;

            if (dashed) {
                float phase = fract(ring.b - TIME * 0.5);
                alpha = ring.r * smoothstep(0.0, 0.08, phase) * (1.0 - smoothstep(0.5, 0.58, phase));
            } else {
                float pulse = mix(0.2, 1.0, 0.5 + 0.5 * cos(TAU * TIME / 2.0));
                alpha = max(ring.r, ring.g * 0.6) * pulse;
            }

            COLOR = vec4(line_color.rgb, line_color.a * alpha) * tint;
        }
        """;

    private static ShaderMaterial? _mask;
    private static Shader? _distances;
    private static Shader? _rooms;
    private static Shader? _ring;
    private static Shader? _show;

    private readonly Action<CanvasItem> _paint;
    private readonly Func<Rect2> _box;
    private readonly ShaderMaterial _material;
    private OutlineStyle _style = OutlineStyle.None;
    private Color _color;

    // While shown: the nodes the ring is baked with, where it is drawn (the host's units) and what it was baked for —
    // the picture's box, the host's place on screen, the UI's scale.
    private Baker? _baker;
    private Rect2 _rect;
    private Rect2 _bakedBox;
    private Transform2D _bakedScreen;
    private float _bakedUnit;
    private bool _isStale;

    // paint: draws the picture on the canvas given, as the host draws it (where it draws it); box: the rect round all
    // of the picture in the host's coordinates.
    public Outline(Action<CanvasItem> paint, Func<Rect2> box)
    {
        _paint = paint;
        _box = box;
        _material = new ShaderMaterial { Shader = _show ??= new Shader { Code = ShowCode } };
        Material = _material;
        // The ring is baked at the screen's pixels, lined up with them, and drawn one to one.
        TextureFilter = TextureFilterEnum.Nearest;
        Visible = false;
    }

    // Shows one small outline under the parent (a node in the tree) for a few frames, then frees it, where something
    // covers it (the main menu's screen): its shaders are compiled then, not when the first outline the player sees
    // shows — a dropped frame there, a few the first time the game runs after an update.
    public static void WarmUp(Node parent)
    {
        var square = new Rect2(0, 0, 16, 16);
        var outline = new Outline(canvas => canvas.DrawRect(square, Colors.White), () => square)
        {
            Position = new Vector2(32, 32),
        };
        outline.Set(OutlineStyle.Pulse, Colors.White);
        parent.AddChild(outline);
        var tree = outline.GetTree();
        // Frames drawn, not processed: nothing is drawn (nor compiled) while the window is minimized.
        var shownAt = Engine.GetFramesDrawn();

        void Count()
        {
            if (Engine.GetFramesDrawn() - shownAt < WarmUpFrames && IsInstanceValid(outline))
            {
                return;
            }

            tree.ProcessFrame -= Count;

            if (IsInstanceValid(outline))
            {
                outline.QueueFree();
            }
        }

        tree.ProcessFrame += Count;
    }

    // Godot turns processing on when a node with _Process is ready: only while shown.
    public override void _Ready()
    {
        SetProcess(_baker != null);
    }

    public void Set(OutlineStyle style, Color color)
    {
        if (color != _color)
        {
            _color = color;
            _material.SetShaderParameter("line_color", color);
        }

        if (style == _style)
        {
            return;
        }

        var isShown = style != OutlineStyle.None;
        _material.SetShaderParameter("dashed", style == OutlineStyle.March);

        if (isShown != (_style != OutlineStyle.None))
        {
            SetShown(isShown);
        }

        _style = style;
    }

    // The picture changed: bake the ring again (while hidden it is baked when shown).
    public void Redraw()
    {
        _isStale = true;
    }

    public override void _Process(double delta)
    {
        // A hidden host (a card under an open side panel) waits: what changed meanwhile is baked when it shows.
        if (_baker == null || !IsVisibleInTree())
        {
            return;
        }

        var screen = GetViewport().GetScreenTransform();
        var toScreen = screen * GetGlobalTransformWithCanvas();
        var unit = (screen * GetCanvasTransform()).X.Length();
        var box = _box();

        if (toScreen.X.Length() <= 0 || unit <= 0
            || (!_isStale && toScreen == _bakedScreen && unit == _bakedUnit && box == _bakedBox))
        {
            return;
        }

        _isStale = false;
        _bakedScreen = toScreen;
        _bakedUnit = unit;
        _bakedBox = box;
        Bake(_baker, toScreen, unit, box);
    }

    public override void _Draw()
    {
        if (_baker != null)
        {
            DrawTextureRect(_baker.Viewport.GetTexture(), _rect, false);
        }
    }

    // Shown: a viewport to bake in, baked at the next frame; hidden: freed.
    private void SetShown(bool isShown)
    {
        Visible = isShown;
        SetProcess(isShown);

        if (!isShown)
        {
            _baker?.Viewport.QueueFree();
            _baker = null;

            return;
        }

        var copy = new Node2D { Material = _mask ??= new ShaderMaterial { Shader = new Shader { Code = MaskCode } } };
        copy.Draw += () => _paint(copy);
        var group = new CanvasGroup
        {
            Material = new ShaderMaterial { Shader = _distances ??= new Shader { Code = DistanceCode } },
        };
        group.AddChild(copy);
        var viewport = new SubViewport
        {
            TransparentBg = true,
            Disable3D = true,
            GuiDisableInput = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
            // Filtered as on the screen, so the mask is the picture the player sees.
            CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.LinearWithMipmaps,
        };
        var rooms = Cover(viewport, _rooms ??= new Shader { Code = RoomCode });
        var ring = Cover(viewport, _ring ??= new Shader { Code = RingCode });
        viewport.AddChild(group);
        // Each pass, once rendered, copied where the next one reads it: the distances, then the distances with the
        // rooms; the ring covers them.
        viewport.AddChild(new BackBufferCopy { CopyMode = BackBufferCopy.CopyModeEnum.Viewport });
        viewport.AddChild(rooms);
        viewport.AddChild(new BackBufferCopy { CopyMode = BackBufferCopy.CopyModeEnum.Viewport });
        viewport.AddChild(ring);
        AddChild(viewport);
        _baker = new Baker(viewport, group, copy, rooms, ring);
        // Nothing drawn until the first bake: the new viewport's texture holds no ring yet.
        _rect = new Rect2();
        _isStale = true;
    }

    // The box with room for the ring, its corner put on a screen pixel; the copy drawn in the baker's pixels (the
    // host's units times the screen's scale, that corner at the origin), so a baker pixel is a screen pixel; the ring
    // rendered once and drawn over the same area.
    private void Bake(Baker baker, Transform2D toScreen, float unit, Rect2 box)
    {
        var line = Math.Max(LineWidth * unit, ThinnestLine);
        var glow = GlowWidth * unit;
        // A gap's room: half its width, the farthest its middle is from the picture.
        var narrow = NarrowGap * unit / 2;
        var wide = WideGap * unit / 2;
        // How far the distances are measured (screen pixels): past the glow and past a wide gap's room.
        var reach = Math.Max(line + glow, wide) + 1;
        // The ring's margin round the picture's box: that and a unit to spare.
        var margin = reach + unit;
        var pixels = toScreen.X.Length();
        var area = box.Grow(margin / pixels);
        var corner = toScreen.AffineInverse() * (toScreen * area.Position).Floor();
        area = new Rect2(corner, area.End - corner);
        var width = SizeOf(area.Size.X * pixels);
        var height = SizeOf(area.Size.Y * pixels);
        // The host's origin in the baker's pixels: the copy is drawn from it, the dashes counted from it.
        var origin = -area.Position * pixels;
        baker.Viewport.Size = new Vector2I(width, height);
        baker.Copy.Transform = new Transform2D(0, new Vector2(pixels, pixels), 0, origin);
        baker.Group.FitMargin = margin;
        _rect = new Rect2(area.Position, new Vector2(width, height) / pixels);

        var distances = (ShaderMaterial)baker.Group.Material;
        distances.SetShaderParameter("reach", reach);
        distances.SetShaderParameter("rings", RingsTo(reach));
        var rooms = (ShaderMaterial)baker.Rooms.Material;
        rooms.SetShaderParameter("reach", reach);
        rooms.SetShaderParameter("narrow", narrow);
        rooms.SetShaderParameter("wide", wide);
        rooms.SetShaderParameter("steps", (int)MathF.Ceiling(wide * RoomSearch));
        var ring = (ShaderMaterial)baker.Ring.Material;
        ring.SetShaderParameter("line_width", line);
        ring.SetShaderParameter("glow_width", glow);
        ring.SetShaderParameter("dash_period", DashPeriod * unit);
        ring.SetShaderParameter("reach", reach);
        ring.SetShaderParameter("origin", origin);

        baker.Copy.QueueRedraw();
        baker.Rooms.QueueRedraw();
        baker.Ring.QueueRedraw();
        baker.Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        QueueRedraw();
    }

    // A side of the baker: the pixels it needs, up to the next step.
    private static int SizeOf(float pixels)
    {
        return Math.Max(1, (int)MathF.Ceiling(pixels / SizeStep)) * SizeStep;
    }

    // Rings of samples out to the radius given (screen pixels).
    private static int RingsTo(float radius)
    {
        return Math.Clamp((int)MathF.Ceiling(radius / RingStep), 1, MostRings);
    }

    // A node drawing a rect over the whole viewport through the shader given (a pass over what is below it).
    private static Node2D Cover(SubViewport viewport, Shader shader)
    {
        var node = new Node2D { Material = new ShaderMaterial { Shader = shader } };
        node.Draw += () => node.DrawRect(new Rect2(Vector2.Zero, viewport.Size), Colors.White);

        return node;
    }

    // The viewport the ring is baked in; its group measuring distances to the copy of the picture; the node finding
    // the rooms from them and the one drawing the ring.
    private sealed record Baker(SubViewport Viewport, CanvasGroup Group, Node2D Copy, Node2D Rooms, Node2D Ring);
}
