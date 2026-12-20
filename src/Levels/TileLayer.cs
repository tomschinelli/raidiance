using Godot;

namespace Raidiance.Levels;

/// <summary>Tiles laid by code. They have no owner, so the editor does not save them with the scene.</summary>
[Tool]
public partial class TileLayer : TileMapLayer
{
    // Godot applies at most 15 lights to anything drawn as one piece, so a layer is drawn in small ones.
    private const int PieceSizeInTiles = 5;

    public TileLayer()
    {
        RenderingQuadrantSize = PieceSizeInTiles;
    }
}
