using System;
using System.Linq;
using Godot;

namespace Raidiance.Enemies;

/// <summary>
/// A shape on the grid of an Enemy that Raiders must fill with Banelight. It has the size of one Section.
/// </summary>
/// <remarks>
/// A maker writes it as rows of text, in which <c>#</c> is a cell of the Pattern. <see cref="StalkerPatterns"/> has the
/// Patterns of a Stalker.
/// </remarks>
public sealed class Pattern
{
    private const char CellOfPattern = '#';

    private readonly string[] _rows;

    private Pattern(string[] rows) => _rows = rows;

    /// <param name="text">One line for each row of cells, from top to bottom.</param>
    public static Pattern FromRows(string text)
    {
        var rows = text.Split('\n', StringSplitOptions.TrimEntries);
        const int side = EnemyGrid.CellsPerSectionSide;
        if (rows.Length != side || rows.Any(row => row.Length != side))
        {
            throw new ArgumentException($"A Pattern needs {side} rows of {side} characters, but this is:\n{text}");
        }

        return new Pattern(rows);
    }

    /// <param name="cell">Counted from the top left of the Section.</param>
    public bool Contains(Vector2I cell) => _rows[cell.Y][cell.X] == CellOfPattern;
}
