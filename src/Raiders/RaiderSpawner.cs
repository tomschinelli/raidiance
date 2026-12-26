using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Makes the Raiders of a Raid appear on each computer in the Party. When the Host makes or removes a Raider, Godot
/// does the same on the other computers.
/// </summary>
/// <remarks>
/// <see cref="RaiderSpawnerHost"/> decides who gets a Raider and where. Only the computer of the Host has it.
/// </remarks>
public partial class RaiderSpawner : MultiplayerSpawner
{
    [Export] private PackedScene _raiderScene = null!;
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

    /// <summary>For the host only: everyone else is sent the Raiders.</summary>
    public void SpawnParty() => _host?.SpawnParty();

    // --- Helpers ---

    private Node CreateRaider(Godot.Collections.Array playerIdAndPosition)
    {
        var raider = _raiderScene.Instantiate<Raider>();
        raider.Prepare(playerIdAndPosition[0].AsInt64(), playerIdAndPosition[1].AsVector2());
        return raider;
    }
}
