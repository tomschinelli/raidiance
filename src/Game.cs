using System;
using Godot;
using Raidiance.Connecting;
using Raidiance.Enemies;
using Raidiance.Levels;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance;

/// <summary>
/// The main node of the game. It starts a Raid as the Host, or it connects to the Raid of a different player.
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

    public override void _Ready()
    {
        Multiplayer.ConnectionFailed += () => QuitWith("Could not reach the host");
        Multiplayer.ServerDisconnected += () => QuitWith("The connection to the host ended");

        switch (LaunchOptions.Parse(OS.GetCmdlineUserArgs()))
        {
            case LaunchOptions.Host:
                Host();
                break;
            case LaunchOptions.Join(var address):
                Join(address);
                break;
            case LaunchOptions.Invalid(var reason):
                QuitWith(reason);
                break;
        }
    }

    /// <summary>
    /// Collects garbage now, because if that happens a moment later, while Godot shuts down, it lets go of textures
    /// too late for Godot to free them, which it then logs as an error.
    /// </summary>
    public override void _ExitTree()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    private void Host()
    {
        var error = DirectConnection.Host(out var peer);
        if (error != Error.Ok)
        {
            QuitWith($"Could not host on UDP port {DirectConnection.UdpPort}: {error}");
            return;
        }

        Multiplayer.MultiplayerPeer = peer;
        var surroundings = new LevelSurroundings(this);
        LevelOverseer = new LevelOverseer(surroundings);
        Paths = new Paths(surroundings);
        StrikeTurns = new StrikeTurns(_stalkersTakeTurns);
        _raiders.SpawnPartyAsItJoins();
        AddChild(new SteadyHurt { Name = nameof(SteadyHurt), LevelOverseer = LevelOverseer });

        if (OS.IsDebugBuild())
        {
            AddChild(new LevelOverseerView { Name = nameof(LevelOverseerView), LevelOverseer = LevelOverseer });
        }
    }

    private void Join(string address)
    {
        var error = DirectConnection.Join(address, out var peer);
        if (error != Error.Ok)
        {
            QuitWith($"Could not join {address}: {error}");
            return;
        }

        Multiplayer.MultiplayerPeer = peer;
    }

    private void QuitWith(string reason)
    {
        GD.PrintErr(reason);
        // The Raiders run for one more frame and must not use a connection that has ended.
        Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
        GetTree().Quit(exitCode: 1);
    }
}
