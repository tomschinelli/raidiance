using Godot;

namespace Raidiance.Levels;

/// <summary>
/// A layer of tiles that the code fills, not a person in the editor. <see cref="Floor"/> and <see cref="Walls"/> use
/// it.
/// </summary>
/// <remarks>
/// The tiles have no owner. Thus, the editor does not save them with the scene.
/// </remarks>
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
