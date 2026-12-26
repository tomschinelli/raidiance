using System.Collections.Generic;
using System.Linq;

namespace Raidiance.Connecting;

/// <summary>
/// The part of the <see cref="PartyConnection"/> that is only on the computer of the Host. It keeps who is in the Party,
/// decides who can join, and decides when a Raid starts and when the old one goes.
/// </summary>
/// <remarks>
/// <para>It exists from the start of hosting until the Host leaves.</para>
/// <para><see cref="RaidPhase"/> tells where the Party is. <see cref="JoinRules"/> decides who may join, and
/// <see cref="PartyNames"/> keeps the names.</para>
/// <para>The Host waits for slow players before a Raid starts, and before the old Raid goes. The page
/// <c>docs/architecture/joining-a-party.md</c> shows why.</para>
/// </remarks>
public sealed class PartyHost(IPartyConnection connection, InternetAccess internet, string version, bool startsInRaid)
{
    private readonly PartyNames _names = new();

    // Whoever was allowed to join, until Godot lets them in or they are gone.
    private readonly Dictionary<long, JoinRules.Joiner> _joining = [];

    // Who may still send messages about the Raid that has ended.
    private readonly HashSet<long> _inOldRaid = [];

    private RaidPhase _raid = startsInRaid ? RaidPhase.Running : RaidPhase.None;

    // Only the first Raid can start without a Lobby.
    private bool _isRaidWithoutLobby = startsInRaid;

    /// <summary>The Raid starts as soon as everyone is ready, but someone is late.</summary>
    public bool IsStartWaiting => _raid is RaidPhase.Starting or RaidPhase.EndingBeforeNext;

    private bool IsSomeoneLate => _joining.Count > 0 || _inOldRaid.Count > 0;

    /// <summary>Another computer has reached this one. It can be the Port Check.</summary>
    public void HearKnock(long playerId)
    {
        connection.SetUsualPatienceWith(playerId);
        internet.HearKnock(playerId);
    }

    /// <summary>Answers a player who asks to join. Whoever may join counts as late until they are in.</summary>
    /// <param name="playerId">The player who asks.</param>
    /// <param name="joiner">What they say about themselves, or nothing if it is not from a player of this game.</param>
    public void AnswerJoiner(long playerId, JoinRules.Joiner? joiner)
    {
        var reasonToRefuse = joiner is null ? JoinRules.WrongVersion : ReasonToRefuse(joiner);
        if (joiner is not null && reasonToRefuse is null)
        {
            _joining[playerId] = joiner;
        }

        connection.HostAnswersJoiner(playerId, new JoinRules.Answer(reasonToRefuse));
    }

    /// <summary>
    /// To be called when Godot lets in a player who was allowed to join. That takes some time, and the Raid may have
    /// started or ended in between. Whoever is refused now still counts as late until they are gone.
    /// </summary>
    public void LetInOrRefuse(long playerId)
    {
        var joiner = _joining[playerId];
        if (ReasonToRefuse(joiner) is { } reason)
        {
            connection.HostTellsToGoAway(playerId, reason);
            return;
        }

        _joining.Remove(playerId);
        if (joiner.SkipsLobby && _raid == RaidPhase.None)
        {
            connection.HostTellsToShowLobby(playerId);
        }
    }

    public void IntroduceIfLetIn(long playerId, string name)
    {
        // Whoever is still joining was refused after all, and says their name before they know.
        if (!_joining.ContainsKey(playerId))
        {
            _names.Add(playerId, name);
            TellNames();
        }
    }

    public void TellNames()
    {
        var players = _names.InJoiningOrder;
        connection.HostTellsToShowNames(
            [.. players.Select(player => player.PlayerId)], [.. players.Select(player => player.Name)]);
    }

    /// <summary>To be called when a player is gone, also one who never got in.</summary>
    public void Remove(long playerId)
    {
        _names.Remove(playerId);
        _joining.Remove(playerId);
        _inOldRaid.Remove(playerId);
        connection.GoOnLater();
    }

    /// <summary>
    /// No one can join from then on. The Raid starts at once, or a moment later if someone is joining right now or has
    /// not left the last Raid yet.
    /// </summary>
    public void StartRaidIfInLobby()
    {
        if (_raid is not (RaidPhase.None or RaidPhase.Ending))
        {
            return;
        }

        _raid = _raid == RaidPhase.None ? RaidPhase.Starting : RaidPhase.EndingBeforeNext;
        internet.StopPortCheck();
        GoOnUnlessSomeoneIsLate();
    }

    /// <summary>
    /// To be called when the Raid has a result. No one can join any more, also not with a launch option, until the Party
    /// is back in the Lobby.
    /// </summary>
    public void StopJoining()
    {
        if (_raid == RaidPhase.Running)
        {
            _raid = RaidPhase.Decided;
        }
    }

    /// <summary>The Party goes back to the Lobby. The old Raid goes once no one sends messages about it any more.</summary>
    /// <param name="others">All players except the Host. Each may still send messages about the Raid.</param>
    /// <param name="reason">Why it ends, which everyone sees in the Lobby.</param>
    public void EndRaidIfThereIsOne(IEnumerable<long> others, string reason)
    {
        if (_raid is not (RaidPhase.Running or RaidPhase.Decided))
        {
            return;
        }

        _raid = RaidPhase.Ending;
        _isRaidWithoutLobby = false;
        _inOldRaid.UnionWith(others);
        internet.ResumePortCheck();
        connection.HostTellsToShowRaidEnd(reason);
        GoOnUnlessSomeoneIsLate();
    }

    /// <summary>To be called when the last message of a player about the old Raid is here.</summary>
    public void FinishOldRaid(long playerId)
    {
        _inOldRaid.Remove(playerId);
        connection.GoOnLater();
    }

    /// <summary>
    /// Takes the next step to or from a Raid. There can be two in a row: the old Raid goes, and then the next one starts.
    /// </summary>
    public void GoOnUnlessSomeoneIsLate()
    {
        if (IsSomeoneLate)
        {
            return;
        }

        if (_raid is RaidPhase.Ending or RaidPhase.EndingBeforeNext)
        {
            _raid = _raid == RaidPhase.Ending ? RaidPhase.None : RaidPhase.Starting;
            connection.HostTellsToForgetOldRaid();
        }

        if (_raid == RaidPhase.Starting)
        {
            _raid = RaidPhase.Running;
            connection.HostTellsToBeginRaid();
        }
    }

    // --- Helpers ---

    private string? ReasonToRefuse(JoinRules.Joiner joiner) =>
        JoinRules.ReasonToRefuse(new JoinRules.Host(version, _isRaidWithoutLobby, _raid), joiner);
}

/// <summary>
/// What the <see cref="PartyHost"/> needs from the connection: to send its decisions to the players.
/// </summary>
/// <remarks>
/// In the game, this is the <see cref="PartyConnection"/>. The tests use one that sends nothing and keeps what it was
/// told.
/// </remarks>
public interface IPartyConnection
{
    /// <summary>From now on, this player may be silent for the usual time before the connection breaks.</summary>
    void SetUsualPatienceWith(long playerId);

    /// <summary>Lets the player in, or tells them why not.</summary>
    void HostAnswersJoiner(long playerId, JoinRules.Answer answer);

    /// <summary>For a player whom the Host refuses after they were allowed to join.</summary>
    void HostTellsToGoAway(long playerId, string reason);

    void HostTellsToShowLobby(long playerId);

    void HostTellsToShowNames(long[] playerIds, string[] names);

    void HostTellsToBeginRaid();

    void HostTellsToShowRaidEnd(string reason);

    void HostTellsToForgetOldRaid();

    /// <summary>Calls <see cref="PartyHost.GoOnUnlessSomeoneIsLate"/> later in this frame.</summary>
    void GoOnLater();
}
