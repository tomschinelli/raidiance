using System;
using System.Collections.Generic;
using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// The connection between the players of a Party. With it, a player hosts, joins or leaves. It tells all players the
/// names in the Party, and it tells them when the Host starts the Raid.
/// </summary>
/// <remarks>
/// <para><see cref="Main"/> shows the correct screen for each event. This node stays in the same place in the Lobby and
/// in the Raid, because messages find it by its path.</para>
/// <para><see cref="DirectConnection"/> makes the connection, and <see cref="PartyNames"/> keeps the names.</para>
/// </remarks>
public partial class Party : Node
{
    private readonly PartyNames _names = new();
    private string _ownName = "";

    /// <summary>The Host started the Raid. The number is how many Raiders the Party has at that moment.</summary>
    public event Action<int>? RaidStarted;

    public event Action? NamesChanged;

    /// <summary>The connection failed or ended for this reason, without the player leaving.</summary>
    public event Action<string>? ConnectionLost;

    /// <summary>In the order in which they joined, or nothing until the Host has sent them.</summary>
    public IReadOnlyList<string> Names { get; private set; } = [];

    public override void _Ready()
    {
        Multiplayer.ConnectedToServer += SayOwnName;
        Multiplayer.ConnectionFailed += () => Lose("Could not reach the host");
        Multiplayer.ServerDisconnected += () => Lose("The connection to the host ended");
        Multiplayer.PeerDisconnected += ForgetName;
    }

    public Error Host(string ownName)
    {
        var error = DirectConnection.Host(out var peer);
        if (error == Error.Ok)
        {
            Multiplayer.MultiplayerPeer = peer;
            _names.Add(Multiplayer.GetUniqueId(), ownName);
            SendNames();
        }

        return error;
    }

    public Error Join(string ownName, string address)
    {
        var error = DirectConnection.Join(address, out var peer);
        if (error == Error.Ok)
        {
            Multiplayer.MultiplayerPeer = peer;
            _ownName = ownName;
        }

        return error;
    }

    public void Leave()
    {
        // Closed here, so that the others know at once and not when the garbage collector comes by.
        var peer = Multiplayer.MultiplayerPeer;
        if (peer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Disconnected)
        {
            peer.Close();
        }

        // The Raiders may run for one more frame and must not use a connection that has ended.
        Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
        _names.Clear();
        Names = [];
    }

    /// <summary>For the Host in the Lobby. No one can join the Party from then on.</summary>
    public void StartRaid()
    {
        Multiplayer.MultiplayerPeer.RefuseNewConnections = true;
        Rpc(MethodName.BeginRaid, Multiplayer.GetPeers().Length + 1);
    }

    private void Lose(string reason)
    {
        Leave();
        ConnectionLost?.Invoke(reason);
    }

    private void SayOwnName() => RpcId(MultiplayerPeer.TargetPeerServer, MethodName.Introduce, _ownName);

    private void ForgetName(long playerId)
    {
        if (Multiplayer.IsServer())
        {
            _names.Remove(playerId);
            SendNames();
        }
    }

    private void SendNames() => Rpc(MethodName.ShowNames, _names.InJoiningOrder);

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Introduce(string name)
    {
        if (Multiplayer.IsServer())
        {
            _names.Add(Multiplayer.GetRemoteSenderId(), name);
            SendNames();
        }
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowNames(string[] names)
    {
        Names = names;
        NamesChanged?.Invoke();
    }

    // Reaches the others before their Raiders do, because Godot keeps reliable messages in order.
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void BeginRaid(int partySize) => RaidStarted?.Invoke(partySize);
}
