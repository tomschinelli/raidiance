using Godot;

namespace Raidiance.Levels;

/// <summary>A placeholder floor; its checks make movement visible.</summary>
[Tool]
public partial class Floor : Node2D
{
    private static readonly Color DarkCheck = new(0.15f, 0.16f, 0.2f);
    private static readonly Color PaleCheck = new(0.17f, 0.18f, 0.22f);

    private Vector2I _sizeInTiles = Vector2I.One;

    [Export]
    public Vector2I SizeInTiles
    {
        get => _sizeInTiles;
        set
        {
            _sizeInTiles = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        for (var x = 0; x < SizeInTiles.X; x++)
        {
            for (var y = 0; y < SizeInTiles.Y; y++)
            {
                var corner = new Vector2(x, y) * Tiles.PixelsPerTile;
                var color = (x + y) % 2 == 0 ? DarkCheck : PaleCheck;
                DrawRect(new Rect2(corner, Vector2.One * Tiles.PixelsPerTile), color);
            }
        }
    }
}
