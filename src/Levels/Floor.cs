using System;
using Godot;

namespace Raidiance.Levels;

/// <summary>
/// Draws the floor of a Room with random floor tiles.
/// </summary>
/// <remarks>
/// Each floor tile fits adjacent to all others. The random selection is always the same. Thus, all players see the same
/// floor.
/// </remarks>
[Tool]
public partial class Floor : Node2D
{
    private const int FloorSource = 1;
    private const int PlainRow = 0;
    private const int LooseDetailsRow = 1;
    private const int TilesPerRow = 6;
    private const int TilesPerLooseDetail = 14;

    private readonly TileLayer _plain = new();
    private readonly TileLayer _looseDetails = new();

    // Also under a Raider who is Downed, who lies under everyone who stands and under what they let go of.
    private const int UnderEveryone = -2;

    private Vector2I _sizeInTiles = Vector2I.One;

    [Export] private TileSet _tiles = null!;

    [Export]
    public Vector2I SizeInTiles
    {
        get => _sizeInTiles;
        set
        {
            _sizeInTiles = value;
            if (IsNodeReady())
            {
                LayTiles();
            }
        }
    }

    public override void _Ready()
    {
        ZIndex = UnderEveryone;
        foreach (var layer in new[] { _plain, _looseDetails })
        {
            layer.TileSet = _tiles;
            AddChild(layer);
        }

        LayTiles();
    }

    private void LayTiles()
    {
        _plain.Clear();
        _looseDetails.Clear();

        var random = new Random(Seed: 1);
        for (var x = 0; x < SizeInTiles.X; x++)
        {
            for (var y = 0; y < SizeInTiles.Y; y++)
            {
                var cell = new Vector2I(x, y);
                _plain.SetCell(cell, FloorSource, new Vector2I(random.Next(TilesPerRow), PlainRow));
                if (random.Next(TilesPerLooseDetail) == 0)
                {
                    _looseDetails.SetCell(cell, FloorSource, new Vector2I(random.Next(TilesPerRow), LooseDetailsRow));
                }
            }
        }
    }
}
