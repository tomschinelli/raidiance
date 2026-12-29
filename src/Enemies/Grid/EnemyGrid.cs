using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Raidiance.Enemies;

/// <summary>
/// The grid of an Enemy: its cells in square Sections, and the Patterns that Raiders must fill, one in each Section.
/// </summary>
/// <remarks>
/// <para>It knows nothing about kinds of Enemy. <see cref="Weakening"/> reveals it, and <see cref="EnemyGridDisplay"/>
/// draws it.</para>
/// <para>Each computer has its own copy. Only the Host decides what changes, and sends all cells to the others.</para>
/// </remarks>
/// <param name="patterns">
/// One for each Section, in rows from the top left. Their number is a square: one for a Stalker, four for an Elder.
/// </param>
public sealed class EnemyGrid(params IReadOnlyList<Pattern> patterns)
{
    public const int CellsPerSectionSide = 7;

    // Enough for each CellState, so that a Section takes 13 bytes in a message.
    private const int BitsPerCell = 2;
    private const int CellsPerByte = 8 / BitsPerCell;
    private const int BitsOfOneCell = (1 << BitsPerCell) - 1;

    /// <summary>At least one cell is different now, on this computer.</summary>
    public event Action? Changed;

    /// <summary>The last hidden cell became revealed now, on this computer. It follows <see cref="Changed"/>.</summary>
    public event Action? LastCellRevealed;

    private readonly int _sectionsPerSide = Mathf.RoundToInt(Mathf.Sqrt(patterns.Count));
    private readonly CellState[,] _states = StatesOfHiddenCells(patterns.Count);

    public Vector2I SizeInCells => new(_states.GetLength(0), _states.GetLength(1));

    /// <summary>Where each cell is, counted from the top left of the whole grid. Always in the same order.</summary>
    public IEnumerable<Vector2I> Cells =>
        from y in Enumerable.Range(0, SizeInCells.Y)
        from x in Enumerable.Range(0, SizeInCells.X)
        select new Vector2I(x, y);

    /// <summary>From 0 to 1. A filled cell counts too, because it was revealed before.</summary>
    public float RevealedShare => (float)Cells.Count(cell => StateOf(cell) != CellState.Hidden) / _states.Length;

    public bool IsWholeGridRevealed => Cells.All(cell => StateOf(cell) != CellState.Hidden);

    /// <param name="cell">Counted from the top left of the whole grid.</param>
    public CellState StateOf(Vector2I cell) => _states[cell.X, cell.Y];

    /// <param name="cell">Counted from the top left of the whole grid.</param>
    public bool IsInPattern(Vector2I cell)
    {
        var section = cell / CellsPerSectionSide;
        var pattern = patterns[section.Y * _sectionsPerSide + section.X];
        return pattern.Contains(cell % CellsPerSectionSide);
    }

    /// <summary>Only the Host calls this. The others get the change with <see cref="TakeOverChangeFromHost"/>.</summary>
    /// <param name="cell">One that is still hidden, counted from the top left of the whole grid.</param>
    public void Reveal(Vector2I cell)
    {
        _states[cell.X, cell.Y] = CellState.Revealed;
        Changed?.Invoke();
        if (IsWholeGridRevealed)
        {
            LastCellRevealed?.Invoke();
        }
    }

    /// <summary>All cells, small enough to send often. <see cref="TakeOverChangeFromHost"/> reads them.</summary>
    public byte[] ToBytes()
    {
        var bytes = new byte[Mathf.CeilToInt((float)_states.Length / CellsPerByte)];
        foreach (var (index, cell) in Cells.Index())
        {
            bytes[index / CellsPerByte] |= (byte)((int)StateOf(cell) << ShiftOf(index));
        }

        return bytes;
    }

    /// <summary>Takes over what happened to the grid of the Host.</summary>
    /// <param name="bytes">From <see cref="ToBytes"/> of the same grid on the computer of the Host.</param>
    public void TakeOverChangeFromHost(byte[] bytes)
    {
        var wasWholeGridRevealed = IsWholeGridRevealed;
        CopyCells(bytes);
        if (IsWholeGridRevealed && !wasWholeGridRevealed)
        {
            LastCellRevealed?.Invoke();
        }
    }

    /// <summary>
    /// Takes over the grid of the Host for a player who joins. Nothing of it happens now, so
    /// <see cref="LastCellRevealed"/> stays silent.
    /// </summary>
    /// <param name="bytes">From <see cref="ToBytes"/> of the same grid on the computer of the Host.</param>
    public void TakeOverForLateJoiner(byte[] bytes) => CopyCells(bytes);

    // --- Helpers ---

    private void CopyCells(byte[] bytes)
    {
        foreach (var (index, cell) in Cells.Index())
        {
            _states[cell.X, cell.Y] = (CellState)((bytes[index / CellsPerByte] >> ShiftOf(index)) & BitsOfOneCell);
        }

        Changed?.Invoke();
    }

    private static CellState[,] StatesOfHiddenCells(int sections)
    {
        var side = Mathf.RoundToInt(Mathf.Sqrt(sections)) * CellsPerSectionSide;
        return new CellState[side, side];
    }

    private static int ShiftOf(int index) => index % CellsPerByte * BitsPerCell;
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
