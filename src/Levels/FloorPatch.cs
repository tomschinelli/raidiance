using Godot;

namespace Raidiance.Levels;

[Tool]
public partial class FloorPatch : Node2D
{
    private static readonly Color DarkCheck = new(0.38f, 0.38f, 0.42f);
    private static readonly Color PaleCheck = new(0.42f, 0.42f, 0.45f);

    /// <summary>The part of the floor it covers, in tiles.</summary>
    public Rect2I Area { get; init; }

    public override void _Draw()
    {
        for (var x = Area.Position.X; x < Area.End.X; x++)
        {
            for (var y = Area.Position.Y; y < Area.End.Y; y++)
            {
                var corner = new Vector2(x, y) * Tiles.PixelsPerTile;
                var color = (x + y) % 2 == 0 ? DarkCheck : PaleCheck;
                DrawRect(new Rect2(corner, Vector2.One * Tiles.PixelsPerTile), color);
            }
        }
    }
}
