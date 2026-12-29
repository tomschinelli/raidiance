using System;
using System.Linq;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// What normal Light does to an Enemy: it reveals the grid, one cell after the other. It picks each cell at random from
/// all cells that are still hidden.
/// </summary>
/// <remarks>
/// Only the Host makes one, because a random cell would be a different one on each computer. More than one Light Source is
/// not faster. The brief Light of a Weapon reveals nothing.
/// </remarks>
/// <param name="secondsToReveal">How long the whole grid takes, which depends on the kind of Enemy.</param>
public sealed class Weakening(EnemyGrid grid, float secondsToReveal, Random random)
{
    private readonly float _secondsPerCell = secondsToReveal / grid.Cells.Count();

    private float _secondsSinceCell;

    /// <summary>For each physics tick. <see cref="EnemyGrid.Changed"/> tells when it revealed something.</summary>
    public void RevealIfInLight(ICharacter enemy, LevelOverseer levelOverseer, float seconds)
    {
        if (!IsRevealing(grid, enemy, levelOverseer))
        {
            return;
        }

        _secondsSinceCell += seconds;
        if (_secondsSinceCell >= _secondsPerCell)
        {
            _secondsSinceCell -= _secondsPerCell;
            var hidden = grid.Cells.Where(cell => grid.StateOf(cell) == CellState.Hidden).ToArray();
            grid.Reveal(hidden[random.Next(hidden.Length)]);
        }
    }

    /// <summary>Whether Light reveals this grid now. Each computer can ask this.</summary>
    public static bool IsRevealing(EnemyGrid grid, ICharacter enemy, LevelOverseer levelOverseer) =>
        !grid.IsWholeGridRevealed && levelOverseer.IsInLastingLight(enemy.Centre);
}
