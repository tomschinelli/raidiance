using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Raidiance.Enemies;

/// <summary>
/// The faint dots that flicker in the grid of an Enemy while Light reveals it. A cell that Light reveals also flickers
/// for a moment, before it shows what it is.
/// </summary>
/// <remarks>
/// It is only for <see cref="EnemyGridDisplay"/> to draw, and changes nothing in the <see cref="EnemyGrid"/>. Each
/// computer picks its own dots, so they differ from screen to screen.
/// </remarks>
public sealed class GridFlicker
{
    // How long one set of dots stays.
    private const float SecondsOfOneStep = 0.08f;
    private const float ShareOfHiddenCellsWithDot = 0.12f;
    private const float SecondsToShowRevealedCell = 5 * SecondsOfOneStep;

    private readonly EnemyGrid _grid;
    private readonly HashSet<Vector2I> _revealedCells = [];
    private readonly Dictionary<Vector2I, float> _secondsUntilShown = [];
    private readonly HashSet<Vector2I> _dots = [];

    private float _secondsOfStepLeft;

    public GridFlicker(EnemyGrid grid)
    {
        _grid = grid;
        grid.Changed += StartOnNewlyRevealedCells;
    }

    /// <summary>For each frame.</summary>
    /// <param name="isLightRevealing">Whether new dots come up.</param>
    public void Continue(float seconds, bool isLightRevealing)
    {
        ContinueRevealedCells(seconds);

        if (!isLightRevealing)
        {
            _dots.Clear();
            _secondsOfStepLeft = 0;
            return;
        }

        _secondsOfStepLeft -= seconds;
        if (_secondsOfStepLeft <= 0)
        {
            _secondsOfStepLeft = SecondsOfOneStep;
            PickDots();
        }
    }

    /// <summary>Whether a dot is in this cell now.</summary>
    public bool IsLit(Vector2I cell) => _secondsUntilShown.TryGetValue(cell, out var secondsLeft)
        ? (int)(secondsLeft / SecondsOfOneStep) % 2 == 0
        : _dots.Contains(cell) && _grid.StateOf(cell) == CellState.Hidden;

    /// <summary>Whether this cell is revealed, but still flickers and does not show it yet.</summary>
    public bool IsStillHiding(Vector2I cell) => _secondsUntilShown.ContainsKey(cell);

    /// <summary>For a grid that was revealed before this computer got it.</summary>
    public void ShowRevealedCellsAtOnce() => _secondsUntilShown.Clear();

    // --- Helpers ---

    private void StartOnNewlyRevealedCells()
    {
        foreach (var cell in _grid.Cells.Where(cell => _grid.StateOf(cell) != CellState.Hidden))
        {
            if (_revealedCells.Add(cell))
            {
                _secondsUntilShown[cell] = SecondsToShowRevealedCell;
            }
        }
    }

    private void ContinueRevealedCells(float seconds)
    {
        foreach (var cell in _secondsUntilShown.Keys.ToArray())
        {
            _secondsUntilShown[cell] -= seconds;
            if (_secondsUntilShown[cell] <= 0)
            {
                _secondsUntilShown.Remove(cell);
            }
        }
    }

    private void PickDots()
    {
        _dots.Clear();
        _dots.UnionWith(_grid.Cells.Where(_ => Random.Shared.NextSingle() < ShareOfHiddenCellsWithDot));
    }
}
