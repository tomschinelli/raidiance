using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Shared;

namespace Raidiance.Levels;

/// <summary>
/// One wall in a Room. It is the part that blocks characters, Shots, Light and Line of Sight.
/// </summary>
/// <remarks>
/// Its position is its top left corner. This class does not draw the wall. <see cref="Walls"/> does that.
/// </remarks>
[Tool]
public partial class Wall : StaticBody2D
{
    private Vector2I _sizeInTiles = Vector2I.One;

    [Export] private CollisionShape2D _collision = null!;
    [Export] private LightOccluder2D _occluder = null!;

    [Export]
    public Vector2I SizeInTiles
    {
        get => _sizeInTiles;
        set
        {
            _sizeInTiles = value;
            if (IsNodeReady())
            {
                Resize();
            }
        }
    }

    public IEnumerable<Vector2I> Cells =>
        from x in Enumerable.Range(0, SizeInTiles.X)
        from y in Enumerable.Range(0, SizeInTiles.Y)
        select (Vector2I)(Position / Tiles.PixelsPerTile).Round() + new Vector2I(x, y);

    private Vector2 Size => SizeInTiles * Tiles.PixelsPerTile;

    public override void _Ready() => Resize();

    private void Resize()
    {
        _collision.Shape = new RectangleShape2D { Size = Size };
        _collision.Position = Size / 2;
        _occluder.Occluder = new OccluderPolygon2D
        {
            Polygon = [Vector2.Zero, new Vector2(Size.X, 0), Size, new Vector2(0, Size.Y)],
            // Only the far sides block, so the top of a wall stays visible from where it is seen or lit.
            CullMode = OccluderPolygon2D.CullModeEnum.CounterClockwise,
        };
    }
}
