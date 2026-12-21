using System;
using Godot;
using Raidiance.Enemies;
using Raidiance.Levels;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance;

/// <summary>
/// One Raid: the Level and the Raiders in it. <see cref="Main"/> makes it when the Raid starts.
/// </summary>
/// <remarks>
/// <para>The computer of the Host runs the rules. It makes the shared objects for them:
/// <see cref="Sight.LevelOverseer"/>, <see cref="Enemies.Paths"/> and <see cref="Enemies.StrikeTurns"/>. The other
/// computers do not have these objects. They only show the results that the Host sends.</para>
/// <para>Each node in the Level can find this node with <see cref="Game.Of"/>.</para>
/// </remarks>
public partial class Game : Node
{
    [Export] private RaiderSpawner _raiders = null!;

    /// <summary>Whether Stalkers attack a Raider one at a time rather than all at once. Only to change by trying it out.</summary>
    [Export] private bool _stalkersTakeTurns = true;

    /// <summary>
    /// How many Raiders the Party had when the Raid started. Everyone has the same number, and it stays the same when
    /// Raiders leave.
    /// </summary>
    public int PartySize { get; private set; }

    /// <summary>Only the host has it, because only the host runs the rules.</summary>
    public LevelOverseer? LevelOverseer { get; private set; }

    /// <summary>Only the host has them, and all Enemies share them.</summary>
    public Paths? Paths { get; private set; }

    /// <summary>Only the host has it; it decides who may attack which Raider.</summary>
    public StrikeTurns? StrikeTurns { get; private set; }

    /// <summary>The Game that this node is part of.</summary>
    public static Game Of(Node node)
    {
        for (var ancestor = node; ancestor is not null; ancestor = ancestor.GetParent())
        {
            if (ancestor is Game game)
            {
                return game;
            }
        }

        throw new InvalidOperationException($"{node.GetPath()} is not part of a Game");
    }

    /// <summary>To be called before it enters the tree, so that the whole Level can rely on it from the start.</summary>
    public void Prepare(int partySize) => PartySize = partySize;

    public override void _Ready()
    {
        if (Multiplayer.IsServer())
        {
            RunRules();
        }
    }

    private void RunRules()
    {
        var surroundings = new LevelSurroundings(this);
        LevelOverseer = new LevelOverseer(surroundings);
        Paths = new Paths(surroundings);
        StrikeTurns = new StrikeTurns(_stalkersTakeTurns);
        _raiders.SpawnParty();
        AddChild(new SteadyHurt { Name = nameof(SteadyHurt), LevelOverseer = LevelOverseer });

        if (OS.IsDebugBuild())
        {
            AddChild(new LevelOverseerView { Name = nameof(LevelOverseerView), LevelOverseer = LevelOverseer });
        }
    }
}
