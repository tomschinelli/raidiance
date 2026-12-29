using System;
using Raidiance.Enemies;

namespace Raidiance.Levels;

/// <summary>
/// The part of a <see cref="PracticeDummy"/> that is only on the computer of the Host. It lets Light reveal the
/// grid, and tells all players which cells are revealed.
/// </summary>
/// <remarks>
/// The Host always sends the whole grid. Thus, the grid is the same on all computers.
/// </remarks>
public sealed class PracticeDummyHost
{
    private readonly PracticeDummy _dummy;
    private readonly EnemyGrid _grid;
    private readonly Weakening _weakening;

    public PracticeDummyHost(PracticeDummy dummy, EnemyGrid grid)
    {
        _dummy = dummy;
        _grid = grid;
        _weakening = new Weakening(grid, dummy.SecondsToReveal, new Random());
        grid.Changed += () => dummy.HostTellsToChangeGrid(grid.ToBytes());
    }

    /// <summary>For the dummy to call in each physics tick.</summary>
    public void RevealIfInLight(float seconds) =>
        _weakening.RevealIfInLight(_dummy, Game.Of(_dummy).LevelOverseer, seconds);

    /// <summary>Someone who joins later starts with a hidden grid, not with what is revealed since.</summary>
    public void TellLateJoiner(long playerId) => _dummy.HostTellsLateJoinerTheGrid(_grid.ToBytes(), playerId);
}
