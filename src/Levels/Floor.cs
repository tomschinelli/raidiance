using Godot;

namespace Raidiance.Levels;

/// <summary>A placeholder floor; its checks make movement visible.</summary>
[Tool]
public partial class Floor : Node2D
{
    // Godot applies at most 15 lights to anything drawn as one piece, so the floor is drawn in small ones.
    private const int PatchSizeInTiles = 5;

    private Vector2I _sizeInTiles = Vector2I.One;

    [Export]
    public Vector2I SizeInTiles
    {
        get => _sizeInTiles;
        set
        {
            _sizeInTiles = value;
            if (IsNodeReady())
            {
                LayPatches();
            }
        }
    }

    public override void _Ready() => LayPatches();

    private void LayPatches()
    {
        foreach (var patch in GetChildren())
        {
            patch.QueueFree();
        }

        var whole = new Rect2I(Vector2I.Zero, SizeInTiles);
        for (var x = 0; x < SizeInTiles.X; x += PatchSizeInTiles)
        {
            for (var y = 0; y < SizeInTiles.Y; y += PatchSizeInTiles)
            {
                var patch = new Rect2I(x, y, PatchSizeInTiles, PatchSizeInTiles);
                AddChild(new FloorPatch { Area = patch.Intersection(whole) });
            }
        }
    }
}
