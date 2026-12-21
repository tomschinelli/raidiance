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
/// <para><see cref="DirectConnection"/> makes the connection, and <see cref="PartyNames"/> keeps the names.
/// <see cref="JoinRules"/> decides who may join. The Host decides before Godot lets the new player into the game.
/// Thus, a refused player never gets the Raiders, and gets the reason before the connection closes.</para>
/// </remarks>
public partial class PartyConnection : Node
{
    public const string HostOutOfReach = "Could not reach the host";

    private readonly PartyNames _names = new();
    private string _ownName = "";
    private bool _skipsLobby;
    private bool _raidRunning;

    /// <summary>The Host started the Raid. The number is how many Raiders the Party has at that moment.</summary>
    public event Action<int>? RaidStarted;

    public event Action? NamesChanged;

    /// <summary>The connection failed or ended for this reason, without the player leaving.</summary>
    public event Action<string>? ConnectionLost;

    /// <summary>In the order in which they joined, or nothing until the Host has sent them.</summary>
    public IReadOnlyList<string> Names { get; private set; } = [];

    /// <summary>The version of the game. Players with another version cannot join. Tests may pretend another one.</summary>
    public string Version { get; set; } = ProjectSettings.GetSetting("application/config/version", "dev").AsString();

    public override void _Ready()
    {
        var authentication = (SceneMultiplayer)Multiplayer;
        authentication.AuthCallback = Callable.From<long, byte[]>(HandleAuthentication);
        authentication.PeerAuthenticating += id =>
        {
            if (!Multiplayer.IsServer())
            {
                authentication.SendAuth((int)id, new JoinRules.Joiner(Version, _skipsLobby).ToBytes());
            }
        };
        Multiplayer.ConnectedToServer += SayOwnName;
        Multiplayer.ConnectedToServer += () => DirectConnection.WaitAsUsual(Multiplayer.MultiplayerPeer);
        Multiplayer.ConnectionFailed += () => Lose(HostOutOfReach);
        Multiplayer.ServerDisconnected += () => Lose("The connection to the host ended");
        Multiplayer.PeerDisconnected += ForgetName;
    }

    /// <param name="ownName">The name of the player.</param>
    /// <param name="skipsLobby">The Raid starts at once, because of a launch option.</param>
    public Error Host(string ownName, bool skipsLobby)
    {
        var error = DirectConnection.Host(out var peer);
        if (error == Error.Ok)
        {
            _skipsLobby = skipsLobby;
            _raidRunning = skipsLobby;
            Multiplayer.MultiplayerPeer = peer;
            _names.Add(Multiplayer.GetUniqueId(), ownName);
            SendNames();
        }

        return error;
    }

    /// <param name="ownName">The name of the player.</param>
    /// <param name="address">The network address of the Host.</param>
    /// <param name="skipsLobby">The player goes into the Raid at once, because of a launch option.</param>
    public Error Join(string ownName, string address, bool skipsLobby)
    {
        var error = DirectConnection.Join(address, out var peer);
        if (error == Error.Ok)
        {
            Multiplayer.MultiplayerPeer = peer;
            _ownName = ownName;
            _skipsLobby = skipsLobby;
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
        _raidRunning = true;
        Rpc(MethodName.BeginRaid, Multiplayer.GetPeers().Length + 1);
    }

    // The Host answers each joiner. A refused joiner closes the connection.
    private void HandleAuthentication(long peerId, byte[] data)
    {
        var id = (int)peerId;
        var authentication = (SceneMultiplayer)Multiplayer;
        if (Multiplayer.IsServer())
        {
            var joiner = JoinRules.Joiner.Read(data);
            var reason = joiner is null
                ? JoinRules.WrongVersion
                : JoinRules.ReasonToRefuse(new JoinRules.Host(Version, _skipsLobby, _raidRunning), joiner);
            authentication.SendAuth(id, new JoinRules.Answer(reason).ToBytes());
            if (reason is null)
            {
                authentication.CompleteAuth(id);
            }
        }
        else
        {
            var answer = JoinRules.Answer.Read(data) ?? new JoinRules.Answer(JoinRules.WrongVersion);
            if (answer.ReasonToRefuse is null)
            {
                authentication.CompleteAuth(id);
            }
            else
            {
                Lose(answer.ReasonToRefuse);
            }
        }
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
