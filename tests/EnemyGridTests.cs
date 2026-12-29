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

    [Fact]
    public void A_grid_reports_once_that_its_last_cell_is_revealed()
    {
        var grid = new EnemyGrid(PatternOfOneCell(0));
        var reports = 0;
        grid.LastCellRevealed += () => reports++;

        foreach (var cell in grid.Cells)
        {
            grid.Reveal(cell);
        }
        grid.TakeOverChangeFromHost(grid.ToBytes());

        Assert.Equal(1, reports);
    }

    [Fact]
    public void A_player_learns_of_the_last_revealed_cell_from_the_grid_of_the_Host()
    {
        var gridOfHost = RevealedGrid();
        var gridOfPlayer = new EnemyGrid(PatternOfOneCell(0));
        var reports = 0;
        gridOfPlayer.LastCellRevealed += () => reports++;

        gridOfPlayer.TakeOverChangeFromHost(gridOfHost.ToBytes());

        Assert.Equal(1, reports);
    }

    [Fact]
    public void A_player_who_joins_later_gets_a_revealed_grid_without_a_report_of_its_last_cell()
    {
        var gridOfHost = RevealedGrid();
        var gridOfLateJoiner = new EnemyGrid(PatternOfOneCell(0));
        var reports = 0;
        gridOfLateJoiner.LastCellRevealed += () => reports++;

        gridOfLateJoiner.TakeOverForLateJoiner(gridOfHost.ToBytes());

        Assert.True(gridOfLateJoiner.IsWholeGridRevealed);
        Assert.Equal(0, reports);
    }

    private static EnemyGrid RevealedGrid()
    {
        var grid = new EnemyGrid(PatternOfOneCell(0));
        foreach (var cell in grid.Cells)
        {
            grid.Reveal(cell);
        }

        return grid;
    }

    /// <summary>With its one cell in the top row.</summary>
    private static Pattern PatternOfOneCell(int column)
    {
        var emptyRow = new string('.', Side);
        var topRow = emptyRow.Remove(column, 1).Insert(column, "#");
        return Pattern.FromRows(string.Join('\n', [topRow, .. Enumerable.Repeat(emptyRow, Side - 1)]));
    }
}
