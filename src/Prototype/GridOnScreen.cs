using Godot;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. How large the grids at the bottom right of the screen are, and where they lie. <see cref="ShapeHud"/> and
/// <see cref="AimedEnemyHud"/> both use it, so that a player can compare the two.
/// </summary>
/// <remarks>
/// Each cell covers whole pixels of the window, or some cells would look wider than others. Thus, a grid gets a little
/// larger or smaller with its number of cells.
/// </remarks>
/// <param name="GridSize">How many cells it has on each side.</param>
/// <param name="CellSize">With the gap after it.</param>
public readonly record struct GridOnScreen(int GridSize, float CellSize, float Gap, Vector2 Corner)
{
    public const float Border = 3;
    public const float NumbersHeight = 16;

    private const float Margin = 16;
    private const float BetweenGrids = 18;
    private const float ShareOfWindowHeight = 0.26f;
    private const float GapShareOfCell = 0.125f;

    public float Side => GridSize * CellSize;

    /// <summary>With room below it for the numbers of the Modes.</summary>
    /// <param name="fromRight">0 for the one in the corner of the screen, 1 for the one to the left of it.</param>
    public static GridOnScreen AtBottomRight(Viewport viewport, int gridSize, int fromRight)
    {
        // The window stretches what is drawn by a fraction.
        var stretch = viewport.GetStretchTransform().Scale.X;
        var screen = viewport.GetVisibleRect().Size;
        var cellPixels = Mathf.Max(2, Mathf.Round(screen.Y * stretch * ShareOfWindowHeight / gridSize));
        var gapPixels = Mathf.Max(1, Mathf.Round(cellPixels * GapShareOfCell));
        var side = gridSize * cellPixels / stretch;
        var corner = screen - new Vector2(Margin + side + fromRight * (side + BetweenGrids), Margin + side + NumbersHeight);
        return new GridOnScreen(gridSize, cellPixels / stretch, gapPixels / stretch, (corner * stretch).Round() / stretch);
    }

    public Rect2 BoxOf(Vector2I cell) =>
        new(Corner + (Vector2)cell * CellSize, Vector2.One * (CellSize - Gap));
}
