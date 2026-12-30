using System;
using Godot;
using Raidiance.Enemies;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance;

/// <summary>
/// The part of the <see cref="Game"/> that is only on the computer of the Host. It has the rules that all Raiders and
/// Enemies in the Raid share, and it ends the Raid when the Party wins or loses.
/// </summary>
/// <remarks>
/// <para><see cref="RaidEnding"/> decides the <see cref="RaidResult"/>. This class then has the <see cref="Game"/> tell
/// it to all players, and a moment later it says that they have seen it.</para>
/// <para>Raiders and Enemies find these rules through <see cref="Game.Host"/>. The rules on Light and sight are in
/// <see cref="Game.LevelOverseer"/>, because each computer has them.</para>
/// </remarks>
public sealed class GameHost
{
    /// <summary>The Raid has a result now, and all players know it.</summary>
    public event Action? ResultDecided;

    /// <summary>Everyone has seen the result for long enough.</summary>
    public event Action<RaidResult>? ResultSeen;

    private readonly Game _game;
    private readonly RaidEnding _ending = new();

    public GameHost(Game game, bool stalkersTakeTurns)
    {
        _game = game;
        Paths = new Paths(game.Surroundings);
        StalkerStrikeTurns = new StalkerStrikeTurns(stalkersTakeTurns);
    }

    /// <summary>All Enemies share them.</summary>
    public Paths Paths { get; }

    /// <summary>Decides who may attack which Raider.</summary>
    public StalkerStrikeTurns StalkerStrikeTurns { get; }

    /// <summary>For the Game to call in each physics tick.</summary>
    public void DecideAndEndRaid(float seconds)
    {
        if (_ending.IsOver)
        {
            return;
        }

        _ending.Tick(Raider.All.Members(_game.GetTree()), seconds);
        if (_ending.Result is not { } result)
        {
            return;
        }

        if (!_game.IsDecided)
        {
            _game.HostTellsToShowResult(result);
            ResultDecided?.Invoke();
        }

        if (_ending.IsOver)
        {
            ResultSeen?.Invoke(result);
        }
    }

    /// <summary>Only once <see cref="Game.Host"/> is set, because the Raiders may ask for the rules.</summary>
    public void StartRaid(RaiderSpawner raiders)
    {
        raiders.SpawnPartyOnHost();
        // PROTOTYPE
        _game.EnemyRounds.StartAgainOnHost();
        _game.AddChild(new SteadyHurt { Name = nameof(SteadyHurt), LevelOverseer = _game.LevelOverseer });
        if (OS.IsDebugBuild())
        {
            _game.AddChild(new LevelOverseerView { Name = nameof(LevelOverseerView), LevelOverseer = _game.LevelOverseer });
        }
    }

    /// <summary>The Party wins, unless the Raid already has a result.</summary>
    public void DefeatBoss() => _ending.DefeatBoss();
}
