using System;
using System.Collections.Generic;
using System.Reflection;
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
/// <para>A player can be between the answer of the Host and the Lobby when the Host starts the Raid. The Host then
/// refuses that player after all, and the Raid starts when that player is gone. If it started before, Godot would send
/// the Raiders to a player who has no Raid to put them in.</para>
/// </remarks>
public partial class PartyConnection : Node
{
    public const string HostOutOfReach = "Could not reach the host";

    private readonly PartyNames _names = new();
    private string _ownName = "";
    private bool _skipsLobby;
    private bool _raidRunning;

    // Only the Host has them: whoever it allowed to join, until Godot lets them in or they are gone.
    private readonly Dictionary<long, JoinRules.Joiner> _joining = [];
    private bool _raidWaitsForJoining;
    private PortOpening? _portOpening;
    private PortOpening? _portClosing;

    // Quitting waits this long for the router to close the port, and then gives up.
    private static readonly TimeSpan MostWaitingForRouter = TimeSpan.FromSeconds(3);

    /// <summary>The Host started the Raid. The number is how many Raiders the Party has at that moment.</summary>
    public event Action<int>? RaidStarted;

    public event Action? NamesChanged;

    /// <summary>The router answered the request of <see cref="OpenRouter"/>. It comes on the main thread.</summary>
    public event Action<RouterAnswer>? RouterAnswered;

    /// <summary>The router of the Host. Tests use a fake one, so that no check changes the real router.</summary>
    public IRouter Router { get; set; } = new UpnpRouter();

    /// <summary>The connection failed or ended for this reason, without the player leaving.</summary>
    public event Action<string>? ConnectionLost;

    /// <summary>In the order in which they joined, or nothing until the Host has sent them.</summary>
    public IReadOnlyList<string> Names { get; private set; } = [];

    /// <summary>The version of the game. Players with another version cannot join. Tests may pretend another one.</summary>
    public string Version { get; set; } = typeof(PartyConnection).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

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
        Multiplayer.PeerConnected += AskAgain;
        Multiplayer.PeerDisconnected += ForgetName;
        Multiplayer.PeerDisconnected += StopJoining;
        authentication.PeerAuthenticationFailed += StopJoining;
    }

    public override void _Process(double delta)
    {
        if (_portOpening?.TakeAnswer() is { } answer)
        {
            RouterAnswered?.Invoke(answer);
        }
    }

    /// <summary>Quitting closes the port too, also when the window closes and no one leaves the Lobby.</summary>
    public override void _ExitTree()
    {
        Leave();
        _portClosing?.WaitUntilClosed(MostWaitingForRouter);
    }

    /// <summary>
    /// For the Host. Asks the router to open the port for friends on the internet. The answer comes with
    /// <see cref="RouterAnswered"/>. The port stays open until the Host leaves or quits, also when the Raid starts.
    /// </summary>
    public void OpenRouter()
    {
        if (_portOpening is null && Multiplayer.IsServer())
        {
            _portOpening = new PortOpening(Router, DirectConnection.UdpPort);
            _portOpening.Start();
        }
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
        if (_portOpening is not null)
        {
            _portOpening.Stop();
            _portClosing = _portOpening;
            _portOpening = null;
        }
        _raidWaitsForJoining = false;
        _joining.Clear();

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

    /// <summary>
    /// For the Host in the Lobby. No one can join the Party from then on. The Raid starts at once, or a moment later if
    /// someone is joining right now.
    /// </summary>
    public void StartRaid()
    {
        if (!_raidRunning)
        {
            _raidRunning = true;
            _raidWaitsForJoining = true;
            BeginRaidUnlessSomeoneJoins();
        }
    }

    private void BeginRaidUnlessSomeoneJoins()
    {
        if (_raidWaitsForJoining && _joining.Count == 0)
        {
            _raidWaitsForJoining = false;
            Rpc(MethodName.BeginRaid, Multiplayer.GetPeers().Length + 1);
        }
    }

    private string? ReasonToRefuse(JoinRules.Joiner joiner) =>
        JoinRules.ReasonToRefuse(new JoinRules.Host(Version, _skipsLobby, _raidRunning), joiner);

    // The Host answers each joiner. A refused joiner closes the connection.
    private void HandleAuthentication(long peerId, byte[] data)
    {
        var id = (int)peerId;
        var authentication = (SceneMultiplayer)Multiplayer;
        if (Multiplayer.IsServer())
        {
            var joiner = JoinRules.Joiner.Read(data);
            var answer = new JoinRules.Answer(joiner is null ? JoinRules.WrongVersion : ReasonToRefuse(joiner));
            authentication.SendAuth(id, answer.ToBytes());
            if (joiner is not null && answer.ReasonToRefuse is null)
            {
                _joining[id] = joiner;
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

    // Godot lets a player in some time after the Host allowed it, and the Host may have started the Raid in between.
    private void AskAgain(long playerId)
    {
        if (!_joining.TryGetValue(playerId, out var joiner))
        {
            return;
        }

        if (ReasonToRefuse(joiner) is { } reason)
        {
            RpcId(playerId, MethodName.Refuse, reason);
            DirectConnection.ExpectToLeave(Multiplayer.MultiplayerPeer, (int)playerId);
        }
        else
        {
            StopJoining(playerId);
        }
    }

    private void StopJoining(long playerId)
    {
        _joining.Remove(playerId);
        BeginRaidUnlessSomeoneJoins();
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
        // Someone who is still joining was refused after all, and says their name before they know.
        if (Multiplayer.IsServer() && !_joining.ContainsKey(Multiplayer.GetRemoteSenderId()))
        {
            _names.Add(Multiplayer.GetRemoteSenderId(), name);
            SendNames();
        }
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Refuse(string reason) => Lose(reason);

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
