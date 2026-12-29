using Godot;

namespace Raidiance.Enemies;

/// <summary>
/// The grid of an Enemy: its cells, and the Pattern that Raiders must fill. For now it has one Section.
/// </summary>
/// <remarks>
/// It knows nothing about kinds of Enemy. <see cref="EnemyGridDisplay"/> draws it.
/// </remarks>
public sealed class EnemyGrid(Pattern pattern)
{
    public const int CellsPerSectionSide = 7;

    private readonly CellState[,] _states = new CellState[CellsPerSectionSide, CellsPerSectionSide];

    public Vector2I SizeInCells => new(_states.GetLength(0), _states.GetLength(1));

    /// <param name="cell">Counted from the top left of the whole grid.</param>
    public CellState StateOf(Vector2I cell) => _states[cell.X, cell.Y];

    /// <param name="cell">Counted from the top left of the whole grid.</param>
    public bool IsInPattern(Vector2I cell) => pattern.Contains(cell);
}

/// <summary>
/// What became of one cell in the grid of an Enemy. Each cell starts hidden. Light reveals it, and then an attack can
/// fill it.
/// </summary>
public enum CellState
{
    Hidden,
    Revealed,
    Filled,
}
