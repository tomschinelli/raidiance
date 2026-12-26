using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// The connection between the players of a Party, as each computer has it. With it, a player hosts, joins or leaves, and
/// learns who is in the Party and when the Raid starts or ends.
/// </summary>
/// <remarks>
/// <para><see cref="PartyHost"/> decides who may join and when a Raid starts or goes. Only the computer of the Host has
/// it. <see cref="DirectConnection"/> makes the connection, and <see cref="Main"/> shows the correct screen for each
/// event.</para>
/// <para>This node stays in the same place in the Lobby and in the Raid, because messages find it by its path.</para>
/// <para>How players join, and why a Raid starts and goes in steps: <c>docs/architecture/joining-a-party.md</c>.</para>
/// </remarks>
public partial class PartyConnection : Node, IPartyConnection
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

    private readonly Stopwatch _sinceHeard = new();

    // The same names as in Names, each with its player. It keeps the name of who has left, whose Raider can be there a
    // moment longer.
    private readonly Dictionary<long, string> _namesByPlayer = [];

    private string _ownName = "";

    // Only while this player hosts. Multiplayer.IsServer is also true without any connection.
    private PartyHost? _host;

    /// <summary>For the Host: opens the router for friends on the internet.</summary>
    public InternetAccess Internet { get; } = new();

    /// <summary>
    /// Whether this player goes into the Raid at once, because of a launch option. It is over when a Raid ends or when
    /// this player joins a Party in the Lobby, because everyone is in the Lobby then.
    /// </summary>
    public bool SkipsLobby { get; set; }

    /// <summary>In the order in which they joined, or nothing until the Host has sent them.</summary>
    public IReadOnlyList<string> Names { get; private set; } = [];

    /// <summary>For the Host: the Raid starts as soon as everyone is ready, but someone is late.</summary>
    public bool IsStartWaiting => _host is { IsStartWaiting: true };

    /// <summary>The version of the game. Players with another version cannot join. Tests may pretend another one.</summary>
    public string Version { get; set; } = typeof(PartyConnection).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    private SceneMultiplayer Authentication => (SceneMultiplayer)Multiplayer;

    public override void _Ready()
    {
        Authentication.AuthCallback = Callable.From<long, byte[]>(HandleAuthentication);
        // Else the Host passes on who comes and goes, which logs an error when two are gone in the same moment.
        Authentication.ServerRelay = false;
        Authentication.PeerAuthenticating += HearKnockOrAskToJoin;
        Authentication.PeerAuthenticationFailed += playerId => _host?.Remove(playerId);
        Multiplayer.ConnectedToServer += () => AskHostToIntroduce(_ownName);
        Multiplayer.ConnectedToServer += () => SetUsualPatienceWith(MultiplayerPeer.TargetPeerServer);
        Multiplayer.ConnectionFailed += () => Lose(HostOutOfReach);
        Multiplayer.ServerDisconnected += () => Lose(_sinceHeard.Elapsed > LongestSilence ? BrokenOff : HostLeft);
        Multiplayer.PeerConnected += playerId => _host?.LetInOrRefuse(playerId);
        // Later in this frame, for the same reason as GoOnLater.
        Multiplayer.PeerDisconnected += _ => CallDeferred(MethodName.TellNames);
        Multiplayer.PeerDisconnected += playerId => _host?.Remove(playerId);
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
            _host = new PartyHost(this, Internet, Version, startsInRaid: SkipsLobby);
            Multiplayer.MultiplayerPeer = peer;
            _host.IntroduceIfLetIn(Multiplayer.GetUniqueId(), ownName);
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
        _host = null;

        // Closed here, so that the others know at once and not when the garbage collector comes by.
        var peer = Multiplayer.MultiplayerPeer;
        if (peer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Disconnected)
        {
            peer.Close();
        }

        // The Raiders may run for one more frame and must not use a connection that has ended.
        Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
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
    public void StartRaid() => _host?.StartRaidIfInLobby();

    /// <summary>
    /// For the Host in the Raid, when it has a result. No one can join any more, also not with a launch option, until the
    /// Party is back in the Lobby.
    /// </summary>
    public void StopJoining() => _host?.StopJoining();

    /// <summary>
    /// For the Host in the Raid. The Raid ends for everyone, and the Party stays together in the Lobby, where the Host can
    /// start the next Raid.
    /// </summary>
    /// <param name="reason">Why it ends, which everyone sees in the Lobby.</param>
    public void EndRaid(string reason) => _host?.EndRaidIfThereIsOne([.. Multiplayer.GetPeers()], reason);

    public void SetUsualPatienceWith(long playerId) =>
        DirectConnection.SetUsualPatienceWithSilence(Multiplayer.MultiplayerPeer, (int)playerId);

    // When a player is gone, someone else may have gone in the same moment, and Godot only knows that once it has told
    // about everyone. Until then, it logs an error for a message to all.
    public void GoOnLater() => CallDeferred(MethodName.GoOn);

    // --- Messages ---

    // Before Godot lets a player in, it has one way for messages in both directions. So these two share a receiver.
    private void AskHostToJoin() => Authentication.SendAuth(
        (int)MultiplayerPeer.TargetPeerServer, new JoinRules.Joiner(Version, SkipsLobby).ToBytes());

    public void HostAnswersJoiner(long playerId, JoinRules.Answer answer)
    {
        Authentication.SendAuth((int)playerId, answer.ToBytes());
        if (answer.ReasonToRefuse is null)
        {
            Authentication.CompleteAuth((int)playerId);
        }
    }

    private void HandleAuthentication(long senderId, byte[] data)
    {
        if (_host is not null)
        {
            _host.AnswerJoiner(senderId, JoinRules.Joiner.Read(data));
        }
        else
        {
            ComeInOrGiveUp(JoinRules.Answer.Read(data) ?? new JoinRules.Answer(JoinRules.WrongVersion));
        }
    }

    private void AskHostToIntroduce(string name) =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.IntroduceOnHost, name);

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void IntroduceOnHost(string name) => _host?.IntroduceIfLetIn(Multiplayer.GetRemoteSenderId(), name);

    public void HostTellsToGoAway(long playerId, string reason)
    {
        RpcId(playerId, MethodName.GoAway, reason);
        DirectConnection.ExpectToLeave(Multiplayer.MultiplayerPeer, (int)playerId);
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void GoAway(string reason) => Lose(reason);

    public void HostTellsToShowLobby(long playerId) => RpcId(playerId, MethodName.ShowLobby);

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowLobby() => JoinInLobby();

    public void HostTellsToShowNames(long[] playerIds, string[] names) => Rpc(MethodName.ShowNames, playerIds, names);

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowNames(long[] playerIds, string[] names) => KeepNames(playerIds, names);

    public void HostTellsToBeginRaid() => Rpc(MethodName.BeginRaid, Multiplayer.GetPeers().Length + 1);

    // Reaches the others before their Raiders do, because Godot keeps reliable messages in order.
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void BeginRaid(int partySize) => RaidStarted?.Invoke(partySize);

    public void HostTellsToShowRaidEnd(string reason) => Rpc(MethodName.ShowRaidEnd, reason);

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowRaidEnd(string reason) => GoBackToLobby(reason);

    private void AskHostToFinishOldRaid() =>
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.FinishOldRaidOnHost);

    // The last message of a player about the old Raid, so it takes the same channel as the input before it.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = InputChannel)]
    private void FinishOldRaidOnHost() => _host?.FinishOldRaid(Multiplayer.GetRemoteSenderId());

    public void HostTellsToForgetOldRaid()
    {
        // The Host first. Godot then tells the others to remove the Raiders, which they must still have.
        ForgetOldRaid();
        Rpc(MethodName.ForgetOldRaid);
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ForgetOldRaid() => OldRaidDone?.Invoke();

    // --- Helpers ---

    private void HearKnockOrAskToJoin(long playerId)
    {
        if (_host is not null)
        {
            _host.HearKnock(playerId);
        }
        else
        {
            AskHostToJoin();
        }
    }

    // Both run later in a frame, when this player may not host any more.
    private void TellNames() => _host?.TellNames();

    private void GoOn() => _host?.GoOnUnlessSomeoneIsLate();

    private void NoticeSignsOfLife()
    {
        if (DirectConnection.HeardSomething(Multiplayer.MultiplayerPeer))
        {
            _sinceHeard.Restart();
        }
    }

    // Whoever is refused closes the connection.
    private void ComeInOrGiveUp(JoinRules.Answer answer)
    {
        if (answer.ReasonToRefuse is null)
        {
            Authentication.CompleteAuth((int)MultiplayerPeer.TargetPeerServer);
        }
        else
        {
            Lose(answer.ReasonToRefuse);
        }
    }

    private void Lose(string reason)
    {
        Leave();
        ConnectionLost?.Invoke(reason);
    }

    private void JoinInLobby()
    {
        SkipsLobby = false;
        LobbyJoined?.Invoke();
    }

    private void KeepNames(long[] playerIds, string[] names)
    {
        Names = names;
        for (var index = 0; index < playerIds.Length; index++)
        {
            _namesByPlayer[playerIds[index]] = names[index];
        }

        NamesChanged?.Invoke();
    }

    private void GoBackToLobby(string reason)
    {
        // The next Raid starts from the Lobby, also when a launch option started this one.
        SkipsLobby = false;
        RaidEnded?.Invoke(reason);
        if (_host is null)
        {
            AskHostToFinishOldRaid();
        }
    }
}
