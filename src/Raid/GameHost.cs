using System;
using Godot;
using Raidiance.Enemies;
using Raidiance.Levels;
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
/// <para>Raiders and Enemies find the rules through <see cref="Game.Host"/>.</para>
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
        var surroundings = new LevelSurroundings(game);
        LevelOverseer = new LevelOverseer(surroundings);
        Paths = new Paths(surroundings);
        StalkerStrikeTurns = new StalkerStrikeTurns(stalkersTakeTurns);
    }

    public LevelOverseer LevelOverseer { get; }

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
        _game.AddChild(new SteadyHurt { Name = nameof(SteadyHurt), LevelOverseer = LevelOverseer });
        if (OS.IsDebugBuild())
        {
            _game.AddChild(new LevelOverseerView { Name = nameof(LevelOverseerView), LevelOverseer = LevelOverseer });
        }
    }

    /// <summary>The Party wins, unless the Raid already has a result.</summary>
    public void DefeatBoss() => _ending.DefeatBoss();
}
