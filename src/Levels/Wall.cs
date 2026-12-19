using Godot;

namespace Raidiance.Levels;

/// <summary>A placeholder wall whose position is its top left corner.</summary>
[Tool]
public partial class Wall : StaticBody2D
{
    private static readonly Color Color = new(0.36f, 0.38f, 0.45f);

    private Vector2I _sizeInTiles = Vector2I.One;

    [Export] private CollisionShape2D _collision = null!;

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
        QueueRedraw();
    }
}
