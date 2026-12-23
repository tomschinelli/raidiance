using Raidiance.Connecting;
using static Raidiance.Connecting.HostedParty;

namespace Raidiance.Tests;

public class HostedPartyTests
{
    private const long Host = 1;
    private const long Ben = 900;
    private const long Cleo = 30;

    private static readonly JoinRules.Joiner FromMenu = new("1.0", SkipsLobby: false);
    private static readonly JoinRules.Joiner WithLaunchOption = new("1.0", SkipsLobby: true);

    private readonly HostedParty _party = new("1.0", startsInRaid: false);

    [Fact]
    public void A_Raid_starts_at_once_if_no_one_is_late()
    {
        Assert.True(_party.StartRaid());

        Assert.Equal([Step.RaidStarts], StepsOf(_party));
        Assert.False(_party.IsStartWaiting);
        Assert.Equal(JoinRules.RaidRunning, _party.Answer(Ben, FromMenu).ReasonToRefuse);
    }

    [Fact]
    public void Nothing_happens_in_the_Lobby_until_the_Host_starts_a_Raid()
    {
        Assert.Empty(StepsOf(_party));
        Assert.False(_party.EndRaid([]));
    }

    [Fact]
    public void A_Raid_waits_for_a_player_who_is_joining_and_refuses_them_after_all()
    {
        Assert.Null(_party.Answer(Ben, FromMenu).ReasonToRefuse);
        _party.StartRaid();
        Assert.Empty(StepsOf(_party));
        Assert.True(_party.IsStartWaiting);

        Assert.Equal(JoinRules.RaidStarting, _party.LetIn(Ben).ReasonToRefuse);
        Assert.False(_party.Introduce(Ben, "Ben"));
        Assert.Empty(StepsOf(_party));

        _party.Remove(Ben);
        Assert.Equal([Step.RaidStarts], StepsOf(_party));
        Assert.Empty(_party.NamesInJoiningOrder);
    }

    [Fact]
    public void A_Raid_does_not_wait_for_whoever_is_in_the_Party_already()
    {
        Join(Ben, FromMenu);

        _party.StartRaid();

        Assert.Equal([Step.RaidStarts], StepsOf(_party));
    }

    [Fact]
    public void The_old_Raid_stays_until_everyone_has_finished_it_or_is_gone()
    {
        PlayRaidWith(Ben, Cleo);
        Assert.True(_party.EndRaid([Ben, Cleo]));
        Assert.Empty(StepsOf(_party));
        Assert.Equal(JoinRules.RaidStillEnding, _party.Answer(5, FromMenu).ReasonToRefuse);

        _party.FinishOldRaid(Ben);
        Assert.Empty(StepsOf(_party));

        _party.Remove(Cleo);
        Assert.Equal([Step.OldRaidGoes], StepsOf(_party));
        Assert.Null(_party.Answer(5, FromMenu).ReasonToRefuse);
    }

    [Fact]
    public void The_next_Raid_waits_until_the_old_one_is_gone()
    {
        PlayRaidWith(Ben);
        _party.EndRaid([Ben]);

        Assert.True(_party.StartRaid());
        Assert.Empty(StepsOf(_party));
        Assert.True(_party.IsStartWaiting);

        _party.FinishOldRaid(Ben);
        Assert.Equal([Step.OldRaidGoes, Step.RaidStarts], StepsOf(_party));
        Assert.False(_party.IsStartWaiting);
    }

    [Fact]
    public void A_Raid_starts_and_ends_only_once()
    {
        PlayRaidWith(Ben);
        Assert.False(_party.StartRaid());

        Assert.True(_party.EndRaid([Ben]));
        Assert.False(_party.EndRaid([Ben]));

        Assert.True(_party.StartRaid());
        Assert.False(_party.StartRaid());
    }

    [Fact]
    public void A_Raid_with_a_result_lets_no_one_in_and_still_ends()
    {
        var party = new HostedParty("1.0", startsInRaid: true);
        Assert.Null(party.Answer(Ben, WithLaunchOption).ReasonToRefuse);

        party.StopJoining();

        Assert.Equal(JoinRules.RaidStillEnding, party.LetIn(Ben).ReasonToRefuse);
        Assert.Equal(JoinRules.RaidStillEnding, party.Answer(Cleo, WithLaunchOption).ReasonToRefuse);
        Assert.True(party.EndRaid([]));
    }

    [Fact]
    public void Only_a_Raid_that_skipped_the_Lobby_lets_launch_options_in()
    {
        var party = new HostedParty("1.0", startsInRaid: true);
        Assert.Null(party.Answer(Ben, WithLaunchOption).ReasonToRefuse);
        Assert.Equal(new Welcome(ReasonToRefuse: null, MustShowLobby: false), party.LetIn(Ben));

        party.EndRaid([]);
        party.StartRaid();
        Assert.Equal([Step.OldRaidGoes, Step.RaidStarts], StepsOf(party));

        Assert.Equal(JoinRules.RaidRunning, party.Answer(Cleo, WithLaunchOption).ReasonToRefuse);
    }

    [Fact]
    public void Whoever_skipped_the_Lobby_goes_there_if_the_Party_is_there()
    {
        _party.Answer(Ben, WithLaunchOption);
        _party.Answer(Cleo, FromMenu);

        Assert.True(_party.LetIn(Ben).MustShowLobby);
        Assert.False(_party.LetIn(Cleo).MustShowLobby);
    }

    [Fact]
    public void Another_version_or_another_program_is_refused_and_no_one_waits_for_it()
    {
        Assert.Equal(JoinRules.WrongVersion, _party.Answer(Ben, new("0.9", SkipsLobby: false)).ReasonToRefuse);
        Assert.Equal(JoinRules.WrongVersion, _party.Answer(Cleo, joiner: null).ReasonToRefuse);

        _party.StartRaid();

        Assert.Equal([Step.RaidStarts], StepsOf(_party));
    }

    [Fact]
    public void Names_are_listed_until_their_player_is_gone()
    {
        _party.Introduce(Host, "Anna");
        Join(Ben, FromMenu);
        Assert.True(_party.Introduce(Ben, "Ben"));
        Assert.Equal([(Host, "Anna"), (Ben, "Ben")], _party.NamesInJoiningOrder);

        _party.Remove(Ben);

        Assert.Equal([(Host, "Anna")], _party.NamesInJoiningOrder);
    }

    private void Join(long playerId, JoinRules.Joiner joiner)
    {
        Assert.Null(_party.Answer(playerId, joiner).ReasonToRefuse);
        Assert.Null(_party.LetIn(playerId).ReasonToRefuse);
    }

    private void PlayRaidWith(params long[] others)
    {
        foreach (var playerId in others)
        {
            Join(playerId, FromMenu);
        }

        _party.StartRaid();
        Assert.Equal([Step.RaidStarts], StepsOf(_party));
    }

    private static List<Step> StepsOf(HostedParty party)
    {
        var steps = new List<Step>();
        while (party.GoOn() is { } step)
        {
            steps.Add(step);
        }

        return steps;
    }
}
