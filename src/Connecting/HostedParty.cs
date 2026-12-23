using System.Collections.Generic;

namespace Raidiance.Connecting;

/// <summary>
/// The Party as its Host keeps it: who is in it, who is joining, and where the Party is between the Lobby and the Raid.
/// It exists only on the computer of the Host, from the start of hosting until the Host leaves.
/// </summary>
/// <remarks>
/// <para><see cref="PartyConnection"/> has it, tells it what the players do, and sends the other players what follows
/// from that. This class sends nothing itself.</para>
/// <para><see cref="RaidPhase"/> tells where the Party is. <see cref="JoinRules"/> decides who may join, and
/// <see cref="PartyNames"/> keeps the names.</para>
/// <para>The Host waits for slow players before a Raid starts, and before the old Raid goes. <see cref="GoOn"/> tells
/// when no one is late any more.</para>
/// </remarks>
public sealed class HostedParty(string version, bool startsInRaid)
{
    /// <summary>What happens to the Raid for all players as soon as no one is late.</summary>
    public enum Step
    {
        /// <summary>No more messages about the Raid that ended can come, so everyone can remove it.</summary>
        OldRaidGoes,

        RaidStarts,
    }

    /// <summary>
    /// What the Host tells a player who has just come in: the reason to refuse them after all, or whether they must go
    /// to the Lobby because they skipped it with a launch option.
    /// </summary>
    public readonly record struct Welcome(string? ReasonToRefuse, bool MustShowLobby);

    private readonly PartyNames _names = new();

    // Whoever was allowed to join, until Godot lets them in or they are gone.
    private readonly Dictionary<long, JoinRules.Joiner> _joining = [];

    // Who may still send messages about the Raid that has ended.
    private readonly HashSet<long> _inOldRaid = [];

    private RaidPhase _raid = startsInRaid ? RaidPhase.Running : RaidPhase.None;

    // Only the first Raid can start without a Lobby.
    private bool _isRaidWithoutLobby = startsInRaid;

    public (long PlayerId, string Name)[] NamesInJoiningOrder => _names.InJoiningOrder;

    /// <summary>The Raid starts as soon as everyone is ready, but someone is late.</summary>
    public bool IsStartWaiting => _raid is RaidPhase.Starting or RaidPhase.EndingBeforeNext;

    /// <summary>Answers a player who asks to join. Whoever may join counts as late until they are in.</summary>
    /// <param name="playerId">The player who asks.</param>
    /// <param name="joiner">What they say about themselves, or nothing if it is not from a player of this game.</param>
    public JoinRules.Answer Answer(long playerId, JoinRules.Joiner? joiner)
    {
        if (joiner is null)
        {
            return new JoinRules.Answer(JoinRules.WrongVersion);
        }

        var answer = new JoinRules.Answer(ReasonToRefuse(joiner));
        if (answer.ReasonToRefuse is null)
        {
            _joining[playerId] = joiner;
        }

        return answer;
    }

    /// <summary>
    /// To be called when Godot lets in a player who was allowed to join. That takes some time, and the Raid may have
    /// started or ended in between. Whoever is refused now still counts as late until they are gone.
    /// </summary>
    public Welcome LetIn(long playerId)
    {
        var joiner = _joining[playerId];
        if (ReasonToRefuse(joiner) is { } reason)
        {
            return new Welcome(reason, MustShowLobby: false);
        }

        _joining.Remove(playerId);
        return new Welcome(ReasonToRefuse: null, MustShowLobby: joiner.SkipsLobby && _raid == RaidPhase.None);
    }

    /// <returns>
    /// Whether the player is now on the list. Whoever is still joining was refused after all, and says their name before
    /// they know.
    /// </returns>
    public bool Introduce(long playerId, string name)
    {
        if (_joining.ContainsKey(playerId))
        {
            return false;
        }

        _names.Add(playerId, name);
        return true;
    }

    /// <summary>To be called when a player is gone, also one who never got in.</summary>
    public void Remove(long playerId)
    {
        _names.Remove(playerId);
        _joining.Remove(playerId);
        _inOldRaid.Remove(playerId);
    }

    /// <summary>To be called when the last message of a player about the old Raid is here.</summary>
    public void FinishOldRaid(long playerId) => _inOldRaid.Remove(playerId);

    /// <summary>No one can join from then on. <see cref="GoOn"/> tells when the Raid starts.</summary>
    /// <returns>Whether the Party was in the Lobby, so that a Raid can start.</returns>
    public bool StartRaid()
    {
        if (_raid is not (RaidPhase.None or RaidPhase.Ending))
        {
            return false;
        }

        _raid = _raid == RaidPhase.None ? RaidPhase.Starting : RaidPhase.EndingBeforeNext;
        return true;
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

    /// <summary>The Party goes back to the Lobby. <see cref="GoOn"/> tells when the old Raid goes.</summary>
    /// <param name="others">All players except the Host. Each may still send messages about the Raid.</param>
    /// <returns>Whether there was a Raid to end.</returns>
    public bool EndRaid(IEnumerable<long> others)
    {
        if (_raid is not (RaidPhase.Running or RaidPhase.Decided))
        {
            return false;
        }

        _raid = RaidPhase.Ending;
        _isRaidWithoutLobby = false;
        _inOldRaid.UnionWith(others);
        return true;
    }

    /// <summary>
    /// Takes the next step to or from a Raid if no one is late. There can be two in a row: the old Raid goes, and then
    /// the next one starts.
    /// </summary>
    /// <returns>The step, or nothing if the Party waits for someone or has nothing to do.</returns>
    public Step? GoOn()
    {
        if (_joining.Count > 0 || _inOldRaid.Count > 0)
        {
            return null;
        }

        switch (_raid)
        {
            case RaidPhase.Ending:
                _raid = RaidPhase.None;
                return Step.OldRaidGoes;
            case RaidPhase.EndingBeforeNext:
                _raid = RaidPhase.Starting;
                return Step.OldRaidGoes;
            case RaidPhase.Starting:
                _raid = RaidPhase.Running;
                return Step.RaidStarts;
            default:
                return null;
        }
    }

    private string? ReasonToRefuse(JoinRules.Joiner joiner) =>
        JoinRules.ReasonToRefuse(new JoinRules.Host(version, _isRaidWithoutLobby, _raid), joiner);
}
