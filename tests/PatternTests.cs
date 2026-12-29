using Godot;
using Raidiance.Enemies;

namespace Raidiance.Tests;

public class PatternTests
{
    [Fact]
    public void Each_hash_in_the_rows_of_text_is_a_cell_of_the_Pattern()
    {
        var pattern = Pattern.FromRows(
            """
            ##....#
            .......
            .......
            .......
            .......
            .......
            ...#...
            """);

        Assert.Equal([new(0, 0), new(1, 0), new(6, 0), new(3, 6)], CellsOf(pattern));
    }

    [Fact]
    public void Rows_that_are_not_as_large_as_a_Section_are_refused()
    {
        const string rowsWithOneTooShort = "#######\n#######\n#######\n######\n#######\n#######\n#######";

        Assert.Throws<ArgumentException>(() => Pattern.FromRows(rowsWithOneTooShort));
    }

    private static IEnumerable<Vector2I> CellsOf(Pattern pattern) =>
        from y in Enumerable.Range(0, EnemyGrid.CellsPerSectionSide)
        from x in Enumerable.Range(0, EnemyGrid.CellsPerSectionSide)
        where pattern.Contains(new Vector2I(x, y))
        select new Vector2I(x, y);
}
