using Godot;

namespace Raidiance.Levels;

/// <summary>A placeholder wall whose position is its top left corner.</summary>
[Tool]
public partial class Wall : StaticBody2D
{
    private static readonly Color Color = new(0.62f, 0.64f, 0.7f);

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

    private Vector2 Size => SizeInTiles * Tiles.PixelsPerTile;

    public override void _Ready() => Resize();

    public override void _Draw() => DrawRect(new Rect2(Vector2.Zero, Size), Color);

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
        QueueRedraw();
    }
}
