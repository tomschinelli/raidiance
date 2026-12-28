using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Makes the Raiders of a Raid appear on each computer in the Party. When the Host makes or removes a Raider, Godot
/// does the same on the other computers.
/// </summary>
/// <remarks>
/// <para><see cref="RaiderSpawnerHost"/> decides who gets a Raider and where. Only the computer of the Host has it.</para>
/// <para>Each computer selects the controllers for itself: a <see cref="RaiderPlayerController"/> for the Raider of its
/// own player, and a <see cref="RaiderRemoteController"/> for each other Raider.</para>
/// </remarks>
public partial class RaiderSpawner : MultiplayerSpawner
{
    private const int BeforeTheRaiders = -1;

    [Export] private PackedScene _raiderScene = null!;
    [Export] private PackedScene _playerControllerScene = null!;
    [Export] private Node2D _start = null!;

    // Only on the computer of the Host.
    private RaiderSpawnerHost? _host;

    public override void _Ready()
    {
        SpawnFunction = Callable.From<Godot.Collections.Array, Node>(CreateRaider);

        // Only asked here: once the connection to the host has ended, this computer takes the host's id.
        if (Multiplayer.IsServer())
        {
            _host = new RaiderSpawnerHost(this, _start);
            // Only a Raid started with the launch options lets others in later. PartyConnection makes sure of that.
            Multiplayer.PeerConnected += _host.SpawnRaiderUnlessDecided;
            Multiplayer.PeerDisconnected += _host.RemoveRaiderLater;
        }
    }

    public override void _ExitTree()
    {
        if (_host is not null)
        {
            Multiplayer.PeerConnected -= _host.SpawnRaiderUnlessDecided;
            Multiplayer.PeerDisconnected -= _host.RemoveRaiderLater;
        }
    }

    /// <summary>Everyone else is sent the Raiders.</summary>
    public void SpawnPartyOnHost() => _host?.SpawnParty();

    // --- Helpers ---

    private Node CreateRaider(Godot.Collections.Array playerIdAndPosition)
    {
        var raider = _raiderScene.Instantiate<Raider>();
        raider.Prepare(playerIdAndPosition[0].AsInt64(), playerIdAndPosition[1].AsVector2());
        AddController(raider);
        return raider;
    }

    private void AddController(Raider raider)
    {
        // Only asked here: once the connection to the host has ended, this computer takes the host's id.
        Node controller = raider.PlayerId == Multiplayer.GetUniqueId()
            ? NewPlayerController(raider)
            : new RaiderRemoteController(raider) { Name = "RemoteController" };

        // Godot runs a parent and its earlier children first. But the input must reach the Host before it moves the
        // Raider, and the figure must be in its place and the click with the Weapon before the Weapon continues.
        controller.ProcessPriority = BeforeTheRaiders;
        controller.ProcessPhysicsPriority = BeforeTheRaiders;
        raider.AddChild(controller);
    }

    private RaiderPlayerController NewPlayerController(Raider raider)
    {
        var controller = _playerControllerScene.Instantiate<RaiderPlayerController>();
        controller.Prepare(raider);
        return controller;
    }
}
