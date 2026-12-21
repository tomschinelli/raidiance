using System.Linq;
using Godot;

namespace Raidiance.Levels;

/// <summary>
/// Draws all the walls of a Room together. Thus, walls that touch look like one wall.
/// </summary>
/// <remarks>
/// Each <see cref="Wall"/> below this node tells which tiles it fills.
/// </remarks>
[Tool]
public partial class Walls : Node2D
{
    private const int TerrainSet = 0;
    private const int WallTerrain = 0;
    // The same tiles, holding only the fronts.
    private const int FrontSource = 2;

    private readonly TileLayer _walls = new();
    private readonly TileLayer _fronts = new();

    private Vector2I[] _cells = [];

    [Export] private TileSet _tiles = null!;
    [Export] private ShaderMaterial _frontLook = null!;

    public override void _Ready()
    {
        _walls.TileSet = _fronts.TileSet = _tiles;
        _fronts.Material = _frontLook;
        // Internal, so that the children are walls only.
        AddChild(_walls, @internal: InternalMode.Front);
        AddChild(_fronts, @internal: InternalMode.Front);
        LayTiles();
        SetProcess(Engine.IsEditorHint());
    }

    // Only in the editor, where walls are moved around.
    public override void _Process(double delta) => LayTiles();

    private void LayTiles()
    {
        Vector2I[] cells = [.. GetChildren().OfType<Wall>().SelectMany(wall => wall.Cells).Distinct()];
        if (cells.SequenceEqual(_cells))
        {
            return;
        }

        _cells = cells;
        _walls.Clear();
        _fronts.Clear();
        _walls.SetCellsTerrainConnect([.. cells], TerrainSet, WallTerrain);
        foreach (var cell in cells)
        {
            _fronts.SetCell(cell, FrontSource, _walls.GetCellAtlasCoords(cell));
        }
    }
}
