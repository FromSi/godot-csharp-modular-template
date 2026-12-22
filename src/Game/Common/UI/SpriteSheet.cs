using System;
using System.Collections.Generic;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A picture sheet cut into equal tiles: one file, many icons. <see cref="Get(int)"/> gives a tile by its number
/// (left to right, top to bottom; the columns come from the sheet's width), <see cref="Get(int, int)"/> by column
/// and row; each tile is an <see cref="AtlasTexture"/> made once and shared. <see cref="CreateIcon"/> is a ready
/// icon of a tile. The sheet is read on the first tile asked for — or ahead, on a worker thread, after
/// <see cref="Preload"/> (<see cref="ArtLoader"/>). A game keeps one as a static field of the class that knows
/// what is where on the sheet.
/// </summary>
public sealed class SpriteSheet
{
    private readonly string _path;
    private readonly int _tileWidth;
    private readonly int _tileHeight;
    private readonly Dictionary<int, AtlasTexture> _tiles = [];
    private Texture2D? _sheet;

    // path: "res://…"; the tile's size in the texture's pixels.
    public SpriteSheet(string path, int tileWidth, int tileHeight)
    {
        if (tileWidth <= 0 || tileHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tileWidth), $"{path}: a tile of {tileWidth} × {tileHeight} px has no size");
        }

        _path = path;
        _tileWidth = tileWidth;
        _tileHeight = tileHeight;
    }

    public int Columns => Sheet().GetWidth() / _tileWidth;
    public int Rows => Sheet().GetHeight() / _tileHeight;
    public int Count => Columns * Rows;

    // Starts reading the sheet on a worker thread (while the menu is up): the first tile then waits for nothing.
    public void Preload()
    {
        if (_sheet == null)
        {
            ArtLoader.Request(_path);
        }
    }

    public AtlasTexture Get(int index)
    {
        if (_tiles.TryGetValue(index, out var tile))
        {
            return tile;
        }

        if (index < 0 || index >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"{Describe()}: no tile {index}");
        }

        var region = new Rect2(index % Columns * _tileWidth, index / Columns * _tileHeight, _tileWidth, _tileHeight);
        tile = new AtlasTexture { Atlas = Sheet(), Region = region };
        _tiles[index] = tile;

        return tile;
    }

    public AtlasTexture Get(int column, int row)
    {
        if (column < 0 || column >= Columns || row < 0 || row >= Rows)
        {
            throw new ArgumentOutOfRangeException(
                nameof(column), $"{Describe()}: no tile at column {column}, row {row}");
        }

        return Get(row * Columns + column);
    }

    // An icon of a tile in a square of `size`: the tile whole, its aspect kept; it ignores the mouse.
    public TextureRect CreateIcon(int index, int size)
    {
        return new TextureRect
        {
            Texture = Get(index),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(size, size),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
    }

    private Texture2D Sheet()
    {
        return _sheet ??= ArtLoader.Load<Texture2D>(_path)
            ?? throw new InvalidOperationException($"{_path}: the sheet is not a texture or is missing");
    }

    private string Describe()
    {
        return $"{_path} has {Count} tiles ({Columns} × {Rows} of {_tileWidth} × {_tileHeight} px)";
    }
}
