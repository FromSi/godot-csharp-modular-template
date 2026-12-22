using System;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A nine-patch from a sheet drawn sharper than the screen: its region and its ends are in the texture's pixels, the
/// texture holding the constructor's textureScale of them per screen pixel. Each of the nine pieces is drawn into a
/// rect that much smaller, so the ends keep the size a 1× sheet gives them (a <see cref="StyleBoxTexture"/> draws a
/// texture pixel as a screen pixel: a 2× sheet would make them twice as thick), the middle stretched. No draw
/// transform is touched. The content margins are in screen pixels, as any stylebox's. A tint multiplies it (a value
/// over 1 lightens: a button's plate under the mouse); a frame leaves its middle out. Take it for frames and button
/// plates drawn at 2× or 4× for QHD / 4K windows.
/// </summary>
public partial class ScaledNinePatch : StyleBox
{
    private readonly Texture2D _texture;
    private readonly Rect2 _region;
    private readonly Vector2 _topLeft;
    private readonly Vector2 _bottomRight;
    private readonly float _textureScale;
    private readonly Color _modulate;
    private readonly bool _drawsCenter;

    // region and the ends (left, top, right, bottom): texture pixels; textureScale: texture pixels per screen pixel.
    public ScaledNinePatch(Texture2D texture, Rect2 region, Vector2 topLeft, Vector2 bottomRight, float textureScale)
        : this(texture, region, topLeft, bottomRight, textureScale, Colors.White, true)
    {
    }

    public ScaledNinePatch(Texture2D texture, Rect2 region, Vector2 topLeft, Vector2 bottomRight, float textureScale,
        Color modulate, bool drawsCenter)
    {
        _texture = texture;
        _region = region;
        _topLeft = topLeft;
        _bottomRight = bottomRight;
        _textureScale = textureScale;
        _modulate = modulate;
        _drawsCenter = drawsCenter;
    }

    // The ends on the screen: what a caller must leave room for.
    public float ScreenEndLeft => _topLeft.X / _textureScale;
    public float ScreenEndRight => _bottomRight.X / _textureScale;

    // The three columns and rows of the source and of the screen: the ends whole (shrunk), the middle stretched. A
    // middle drawn narrower than its source / textureScale takes only that much of the source, around its middle (a
    // stretched middle is alike along its length): squeezed whole, it would make the card pick a far mipmap — a dark
    // blot.
    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        float[] screenX = [rect.Position.X, rect.Position.X + _topLeft.X / _textureScale,
            rect.End.X - _bottomRight.X / _textureScale, rect.End.X];
        float[] screenY = [rect.Position.Y, rect.Position.Y + _topLeft.Y / _textureScale,
            rect.End.Y - _bottomRight.Y / _textureScale, rect.End.Y];
        var sourceX = Spans(_region.Position.X, _region.End.X, _topLeft.X, _bottomRight.X, screenX[2] - screenX[1]);
        var sourceY = Spans(_region.Position.Y, _region.End.Y, _topLeft.Y, _bottomRight.Y, screenY[2] - screenY[1]);
        var texture = _texture.GetRid();

        for (var row = 0; row < 3; row++)
        {
            for (var column = 0; column < 3; column++)
            {
                var screen = new Rect2(screenX[column], screenY[row], screenX[column + 1] - screenX[column],
                    screenY[row + 1] - screenY[row]);

                if ((row == 1 && column == 1 && !_drawsCenter) || screen.Size.X <= 0 || screen.Size.Y <= 0)
                {
                    continue;
                }

                var source = new Rect2(sourceX[column].Start, sourceY[row].Start,
                    sourceX[column].End - sourceX[column].Start, sourceY[row].End - sourceY[row].Start);
                RenderingServer.CanvasItemAddTextureRectRegion(toCanvasItem, screen, texture, source, _modulate,
                    false, true);
            }
        }
    }

    // A side's three source spans: the two ends whole, the middle at most screenMiddle × textureScale wide.
    private (float Start, float End)[] Spans(float start, float end, float startEnd, float endEnd, float screenMiddle)
    {
        var middleStart = start + startEnd;
        var middleEnd = end - endEnd;
        var room = Math.Max(0, screenMiddle) * _textureScale;

        if (middleEnd - middleStart > room)
        {
            var center = (middleStart + middleEnd) / 2;
            middleStart = center - room / 2;
            middleEnd = center + room / 2;
        }

        return [(start, start + startEnd), (middleStart, middleEnd), (end - endEnd, end)];
    }
}
