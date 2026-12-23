using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// The connection between the players of a Party. With it, a player hosts, joins or leaves. It tells all players the
/// names in the Party, and it tells them when the Host starts or ends the Raid.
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
/// <para>A player with a launch option shows the Raid before the Host answers. If the Party is in the Lobby, the Host
/// tells that player to show the Lobby too.</para>
/// <para>When the Raid ends, all players see the Lobby at once, but the old Raid stays for a moment. Messages about it can
/// still be under way, and Godot logs an error for a message about something that is gone. Thus, each player tells the
/// Host when they stop sending. Then the Host removes the old Raid, and then the others do. No one can join and no new
/// Raid starts before that.</para>
/// <para>When the connection ends, Godot does not say why. If the Host was silent before, the connection is lost. If
/// not, the Host left.</para>
/// <para>Only the Host knows all connections. The other players send messages to the Host only.</para>
/// <para><see cref="InternetAccess"/> lets friends on the internet reach the Host, if the Host agrees. This class tells
/// it when the Raid starts and ends, when hosting stops, and which connections reach the Host.</para>
/// </remarks>
public partial class PartyConnection : Node
{
    public const string HostOutOfReach = "Could not reach the host";

    /// <summary>
    /// The channel for what a player does in the Raid, and for saying that no more of it comes. Messages in different
    /// channels can overtake each other, but in one channel a late one is dropped.
    /// </summary>
    public const int InputChannel = 1;

    private const string HostLeft = "The host left";
    private const string BrokenOff = "Connection lost";

    // The Host is heard at least twice a second, and DirectConnection gives up on a silent one only later than this.
    private static readonly TimeSpan LongestSilence = TimeSpan.FromSeconds(2.5);

    private readonly PartyNames _names = new();
    private string _ownName = "";
    private readonly Stopwatch _sinceHeard = new();

    // Only the Host changes it.
    private RaidPhase _raid;

    // Only the Host has them: whoever it allowed to join, until Godot lets them in or they are gone.
    private readonly Dictionary<long, JoinRules.Joiner> _joining = [];

    // Only the Host has them: who may still send messages about the Raid that has ended.
    private readonly HashSet<long> _inOldRaid = [];

    /// <summary>
    /// This player skipped the Lobby with a launch option, but the Host let them in while the Party is in the Lobby.
    /// </summary>
    public event Action? LobbyJoined;

    /// <summary>The Host started the Raid. The number is how many Raiders the Party has at that moment.</summary>
    public event Action<int>? RaidStarted;

    /// <summary>The Raid is over, for this reason, and the Party is back in the Lobby.</summary>
    public event Action<string>? RaidEnded;

    /// <summary>No more messages about the Raid that ended can come, so it can go.</summary>
    public event Action? OldRaidDone;

    public event Action? NamesChanged;

    /// <summary>The connection failed or ended for this reason, without the player leaving.</summary>
    public event Action<string>? ConnectionLost;

    /// <summary>For the Host: opens the router for friends on the internet.</summary>
    public InternetAccess Internet { get; } = new();

    /// <summary>
    /// Whether this player goes into the Raid at once, because of a launch option. It is over when a Raid ends or when
    /// this player joins a Party in the Lobby, because everyone is in the Lobby then.
    /// </summary>
    public bool SkipsLobby { get; set; }

    /// <summary>In the order in which they joined, or nothing until the Host has sent them.</summary>
    public IReadOnlyList<string> Names { get; private set; } = [];

    // The same names, each with its player. It keeps the name of who has left, whose Raider can be there a moment longer.
    private readonly Dictionary<long, string> _namesByPlayer = [];

    /// <summary>For the Host: the Raid starts as soon as everyone is ready, but someone is late.</summary>
    public bool IsStartWaiting => _raid is RaidPhase.Starting or RaidPhase.EndingBeforeNext;

    /// <summary>The version of the game. Players with another version cannot join. Tests may pretend another one.</summary>
    public string Version { get; set; } = typeof(PartyConnection).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public override void _Ready()
    {
        var authentication = (SceneMultiplayer)Multiplayer;
        authentication.AuthCallback = Callable.From<long, byte[]>(HandleAuthentication);
        // Else the Host passes on who comes and goes, which logs an error when two are gone in the same moment.
        authentication.ServerRelay = false;
        authentication.PeerAuthenticating += id =>
        {
            if (Multiplayer.IsServer())
            {
                DirectConnection.WaitAsUsual(Multiplayer.MultiplayerPeer, (int)id);
                Internet.HearKnock(id);
            }
            else
            {
                authentication.SendAuth((int)id, new JoinRules.Joiner(Version, SkipsLobby).ToBytes());
            }
        };
        Multiplayer.ConnectedToServer += SayOwnName;
        Multiplayer.ConnectedToServer += () => DirectConnection.WaitAsUsual(
            Multiplayer.MultiplayerPeer, (int)MultiplayerPeer.TargetPeerServer);
        Multiplayer.ConnectionFailed += () => Lose(HostOutOfReach);
        Multiplayer.ServerDisconnected += () => Lose(_sinceHeard.Elapsed > LongestSilence ? BrokenOff : HostLeft);
        Multiplayer.PeerConnected += AskAgain;
        Multiplayer.PeerDisconnected += ForgetName;
        Multiplayer.PeerDisconnected += StopWaitingFor;
        authentication.PeerAuthenticationFailed += StopWaitingFor;
    }

    public override void _Process(double delta)
    {
        Internet.Poll();
        NoticeSignsOfLife();
    }

    /// <summary>Quitting closes the port too, also when the window closes and no one leaves the Lobby.</summary>
    public override void _ExitTree()
    {
        Leave();
        Internet.WaitForRouter();
    }

    /// <param name="ownName">The name of the player.</param>
    public Error Host(string ownName)
    {
        var error = DirectConnection.Host(out var peer);
        if (error == Error.Ok)
        {
            _raid = SkipsLobby ? RaidPhase.Running : RaidPhase.None;
            Multiplayer.MultiplayerPeer = peer;
            _names.Add(Multiplayer.GetUniqueId(), ownName);
            SendNames();
        }

        return error;
    }

    /// <param name="ownName">The name of the player.</param>
    /// <param name="address">The network address of the Host.</param>
    public Error Join(string ownName, string address)
    {
        var error = DirectConnection.Join(address, out var peer);
        if (error == Error.Ok)
        {
            // Just before the connection closes, and before ServerDisconnected. If this computer stood still for a
            // moment, the goodbye of the Host arrives only now, and the silence was not the Host's.
            peer.PeerDisconnected += _ => NoticeSignsOfLife();
            Multiplayer.MultiplayerPeer = peer;
            _ownName = ownName;
        }

        return error;
    }

    public void Leave()
    {
        Internet.Stop();
        _raid = RaidPhase.None;
        _joining.Clear();
        _inOldRaid.Clear();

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
        _namesByPlayer.Clear();
    }

    /// <summary>
    /// The name of this player, or <see cref="PartyNames.Nameless"/> until the Host has sent it. With a launch option,
    /// the Raider of a player can be there before their name.
    /// </summary>
    public string NameOf(long playerId) => _namesByPlayer.GetValueOrDefault(playerId, PartyNames.Nameless);

    /// <summary>
    /// For the Host in the Lobby. No one can join the Party from then on. The Raid starts at once, or a moment later if
    /// someone is joining right now or has not left the last Raid yet.
    /// </summary>
    public void StartRaid()
    {
        if (_raid is RaidPhase.None or RaidPhase.Ending)
        {
            _raid = _raid == RaidPhase.None ? RaidPhase.Starting : RaidPhase.EndingBeforeNext;
            Internet.StopPortCheck();
            GoOnUnlessSomeoneIsLate();
        }
    }

    /// <summary>
    /// For the Host in the Raid, when it has a result. No one can join any more, also not with a launch option, until the
    /// Party is back in the Lobby.
    /// </summary>
    public void StopJoining()
    {
        if (_raid == RaidPhase.Running)
        {
            _raid = RaidPhase.Decided;
        }
    }

    /// <summary>
    /// For the Host in the Raid. The Raid ends for everyone, and the Party stays together in the Lobby, where the Host can
    /// start the next Raid.
    /// </summary>
    /// <param name="reason">Why it ends, which everyone sees in the Lobby.</param>
    public void EndRaid(string reason)
    {
        if (_raid is not (RaidPhase.Running or RaidPhase.Decided))
        {
            return;
        }

        _raid = RaidPhase.Ending;
        foreach (var playerId in Multiplayer.GetPeers())
        {
            _inOldRaid.Add(playerId);
        }

        Internet.ResumePortCheck();
        Rpc(MethodName.ShowRaidEnd, reason);
        GoOnUnlessSomeoneIsLate();
    }

    private void GoOnUnlessSomeoneIsLate()
    {
        if (_joining.Count > 0 || _inOldRaid.Count > 0)
        {
            return;
        }

        if (_raid is RaidPhase.Ending or RaidPhase.EndingBeforeNext)
        {
            _raid = _raid == RaidPhase.Ending ? RaidPhase.None : RaidPhase.Starting;
            // The Host first. Godot then tells the others to remove the Raiders, which they must still have.
            OldRaidDone?.Invoke();
            Rpc(MethodName.ForgetOldRaid);
        }

        if (_raid == RaidPhase.Starting)
        {
            _raid = RaidPhase.Running;
            Rpc(MethodName.BeginRaid, Multiplayer.GetPeers().Length + 1);
        }
    }

    private string? ReasonToRefuse(JoinRules.Joiner joiner) =>
        JoinRules.ReasonToRefuse(new JoinRules.Host(Version, SkipsLobby, _raid), joiner);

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
            if (joiner.SkipsLobby && _raid == RaidPhase.None)
            {
                RpcId(playerId, MethodName.JoinLobby);
            }

            StopWaitingFor(playerId);
        }
    }

    private void StopWaitingFor(long playerId)
    {
        _joining.Remove(playerId);
        _inOldRaid.Remove(playerId);
        // Later in this frame, for the same reason as the names.
        CallDeferred(MethodName.GoOnUnlessSomeoneIsLate);
    }

    private void NoticeSignsOfLife()
    {
        if (DirectConnection.HeardSomething(Multiplayer.MultiplayerPeer))
        {
            _sinceHeard.Restart();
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
            // Later in this frame. Someone else may have gone in the same moment, and Godot only knows that once it
            // has told about everyone. Until then, it logs an error for a message to all.
            CallDeferred(MethodName.SendNames);
        }
    }

    private void SendNames()
    {
        var players = _names.InJoiningOrder;
        long[] playerIds = [.. players.Select(player => player.PlayerId)];
        string[] names = [.. players.Select(player => player.Name)];
        Rpc(MethodName.ShowNames, playerIds, names);
    }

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
    private void ShowNames(long[] playerIds, string[] names)
    {
        Names = names;
        for (var index = 0; index < playerIds.Length; index++)
        {
            _namesByPlayer[playerIds[index]] = names[index];
        }

        NamesChanged?.Invoke();
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void JoinLobby()
    {
        SkipsLobby = false;
        LobbyJoined?.Invoke();
    }

    // Reaches the others before their Raiders do, because Godot keeps reliable messages in order.
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void BeginRaid(int partySize) => RaidStarted?.Invoke(partySize);

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowRaidEnd(string reason)
    {
        // The next Raid starts from the Lobby, also when a launch option started this one.
        SkipsLobby = false;
        RaidEnded?.Invoke(reason);
        if (!Multiplayer.IsServer())
        {
            RpcId(MultiplayerPeer.TargetPeerServer, MethodName.StopSendingInput);
        }
    }

    // The last message of a player about the old Raid.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = InputChannel)]
    private void StopSendingInput()
    {
        if (Multiplayer.IsServer())
        {
            StopWaitingFor(Multiplayer.GetRemoteSenderId());
        }
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ForgetOldRaid() => OldRaidDone?.Invoke();
}
