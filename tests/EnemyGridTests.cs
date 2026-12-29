using Godot;
using Raidiance.Enemies;

namespace Raidiance.Tests;

public class EnemyGridTests
{
    private const int Side = EnemyGrid.CellsPerSectionSide;

    [Fact]
    public void Each_of_four_Sections_has_its_own_Pattern_in_reading_order()
    {
        var grid = new EnemyGrid(PatternOfOneCell(0), PatternOfOneCell(1), PatternOfOneCell(2), PatternOfOneCell(3));

        var cellsOfPatterns = grid.Cells.Where(grid.IsInPattern);

        Assert.Equal([new(0, 0), new(Side + 1, 0), new(2, Side), new(Side + 3, Side)], cellsOfPatterns);
    }

    /// <summary>With its one cell in the top row.</summary>
    private static Pattern PatternOfOneCell(int column)
    {
        var emptyRow = new string('.', Side);
        var topRow = emptyRow.Remove(column, 1).Insert(column, "#");
        return Pattern.FromRows(string.Join('\n', [topRow, .. Enumerable.Repeat(emptyRow, Side - 1)]));
    }
}
