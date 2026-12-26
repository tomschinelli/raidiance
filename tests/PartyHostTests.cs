using Raidiance.Connecting;

namespace Raidiance.Tests;

public class PartyHostTests
{
    private const long Host = 1;
    private const long Ben = 900;
    private const long Cleo = 30;

    private static readonly JoinRules.Joiner FromMenu = new("1.0", SkipsLobby: false);
    private static readonly JoinRules.Joiner WithLaunchOption = new("1.0", SkipsLobby: true);

    private readonly TestPartyConnection _connection = new();
    private PartyHost _party;

    public PartyHostTests() => _party = HostParty(startsInRaid: false);

    [Fact]
    public void A_Raid_starts_at_once_if_no_one_is_late()
    {
        _party.StartRaidIfInLobby();

        Assert.Equal([Step.RaidBegins], NewSteps());
        Assert.False(_party.IsStartWaiting);
        Assert.Equal(JoinRules.RaidRunning, AnswerTo(Ben, FromMenu));
    }

    [Fact]
    public void Nothing_happens_in_the_Lobby_until_the_Host_starts_a_Raid()
    {
        _party.EndRaidIfThereIsOne([], "");

        Assert.Empty(NewSteps());
    }

    [Fact]
    public void A_Raid_waits_for_a_player_who_is_joining_and_refuses_them_after_all()
    {
        Assert.Null(AnswerTo(Ben, FromMenu));
        _party.StartRaidIfInLobby();
        Assert.Empty(NewSteps());
        Assert.True(_party.IsStartWaiting);

        _party.LetInOrRefuse(Ben);
        Assert.Equal(JoinRules.RaidStarting, _connection.SentAway[Ben]);
        _party.IntroduceIfLetIn(Ben, "Ben");
        Assert.Empty(NewSteps());

        _party.Remove(Ben);
        Assert.Equal([Step.RaidBegins], NewSteps());
        Assert.Empty(NamesNow());
    }

    [Fact]
    public void A_Raid_does_not_wait_for_whoever_is_in_the_Party_already()
    {
        Join(Ben, FromMenu);

        _party.StartRaidIfInLobby();

        Assert.Equal([Step.RaidBegins], NewSteps());
    }

    [Fact]
    public void The_old_Raid_stays_until_everyone_has_finished_it_or_is_gone()
    {
        PlayRaidWith(Ben, Cleo);
        _party.EndRaidIfThereIsOne([Ben, Cleo], "");
        Assert.Equal([Step.RaidEnds], NewSteps());
        Assert.Equal(JoinRules.RaidStillEnding, AnswerTo(5, FromMenu));

        _party.FinishOldRaid(Ben);
        Assert.Empty(NewSteps());

        _party.Remove(Cleo);
        Assert.Equal([Step.OldRaidGoes], NewSteps());
        Assert.Null(AnswerTo(5, FromMenu));
    }

    [Fact]
    public void The_next_Raid_waits_until_the_old_one_is_gone()
    {
        PlayRaidWith(Ben);
        _party.EndRaidIfThereIsOne([Ben], "");

        _party.StartRaidIfInLobby();
        Assert.Equal([Step.RaidEnds], NewSteps());
        Assert.True(_party.IsStartWaiting);

        _party.FinishOldRaid(Ben);
        Assert.Equal([Step.OldRaidGoes, Step.RaidBegins], NewSteps());
        Assert.False(_party.IsStartWaiting);
    }

    [Fact]
    public void A_Raid_starts_and_ends_only_once()
    {
        PlayRaidWith(Ben);
        _party.StartRaidIfInLobby();
        Assert.Empty(NewSteps());

        _party.EndRaidIfThereIsOne([Ben], "");
        _party.EndRaidIfThereIsOne([Ben], "");
        Assert.Equal([Step.RaidEnds], NewSteps());

        _party.StartRaidIfInLobby();
        _party.StartRaidIfInLobby();
        _party.FinishOldRaid(Ben);
        Assert.Equal([Step.OldRaidGoes, Step.RaidBegins], NewSteps());
    }

    [Fact]
    public void A_Raid_with_a_result_lets_no_one_in_and_still_ends()
    {
        _party = HostParty(startsInRaid: true);
        Assert.Null(AnswerTo(Ben, WithLaunchOption));

        _party.StopJoining();

        _party.LetInOrRefuse(Ben);
        Assert.Equal(JoinRules.RaidStillEnding, _connection.SentAway[Ben]);
        Assert.Equal(JoinRules.RaidStillEnding, AnswerTo(Cleo, WithLaunchOption));
        _party.EndRaidIfThereIsOne([], "");
        Assert.Equal([Step.RaidEnds], NewSteps());
    }

    [Fact]
    public void Only_a_Raid_that_skipped_the_Lobby_lets_launch_options_in()
    {
        _party = HostParty(startsInRaid: true);
        Join(Ben, WithLaunchOption);
        Assert.Empty(_connection.SentToLobby);

        _party.EndRaidIfThereIsOne([], "");
        _party.StartRaidIfInLobby();
        Assert.Equal([Step.RaidEnds, Step.OldRaidGoes, Step.RaidBegins], NewSteps());

        Assert.Equal(JoinRules.RaidRunning, AnswerTo(Cleo, WithLaunchOption));
    }

    [Fact]
    public void Whoever_skipped_the_Lobby_goes_there_if_the_Party_is_there()
    {
        Join(Ben, WithLaunchOption);
        Join(Cleo, FromMenu);

        Assert.Equal([Ben], _connection.SentToLobby);
    }

    [Fact]
    public void Another_version_or_another_program_is_refused_and_no_one_waits_for_it()
    {
        Assert.Equal(JoinRules.WrongVersion, AnswerTo(Ben, new("0.9", SkipsLobby: false)));
        Assert.Equal(JoinRules.WrongVersion, AnswerTo(Cleo, joiner: null));

        _party.StartRaidIfInLobby();

        Assert.Equal([Step.RaidBegins], NewSteps());
    }

    [Fact]
    public void Names_are_listed_until_their_player_is_gone()
    {
        _party.IntroduceIfLetIn(Host, "Anna");
        Join(Ben, FromMenu);
        _party.IntroduceIfLetIn(Ben, "Ben");
        Assert.Equal([(Host, "Anna"), (Ben, "Ben")], _connection.Names);

        _party.Remove(Ben);

        Assert.Equal([(Host, "Anna")], NamesNow());
    }

    private PartyHost HostParty(bool startsInRaid) => new(_connection, new InternetAccess(), "1.0", startsInRaid);

    private void Join(long playerId, JoinRules.Joiner joiner)
    {
        Assert.Null(AnswerTo(playerId, joiner));
        _party.LetInOrRefuse(playerId);
        Assert.DoesNotContain(playerId, _connection.SentAway.Keys);
    }

    private void PlayRaidWith(params long[] others)
    {
        foreach (var playerId in others)
        {
            Join(playerId, FromMenu);
        }

        _party.StartRaidIfInLobby();
        Assert.Equal([Step.RaidBegins], NewSteps());
    }

    /// <summary>The reason to refuse them, or nothing if they may join.</summary>
    private string? AnswerTo(long playerId, JoinRules.Joiner? joiner)
    {
        _party.AnswerJoiner(playerId, joiner);
        return _connection.Answers[playerId].ReasonToRefuse;
    }

    private (long PlayerId, string Name)[] NamesNow()
    {
        _party.TellNames();
        return _connection.Names;
    }

    /// <summary>What happened to the Raid since the last time, at the end of the frame.</summary>
    private Step[] NewSteps()
    {
        if (_connection.MustGoOn)
        {
            _connection.MustGoOn = false;
            _party.GoOnUnlessSomeoneIsLate();
        }

        Step[] steps = [.. _connection.Steps];
        _connection.Steps.Clear();
        return steps;
    }

    private enum Step
    {
        RaidBegins,
        RaidEnds,
        OldRaidGoes,
    }

    private sealed class TestPartyConnection : IPartyConnection
    {
        public Dictionary<long, JoinRules.Answer> Answers { get; } = [];

        public Dictionary<long, string> SentAway { get; } = [];

        public List<long> SentToLobby { get; } = [];

        public (long PlayerId, string Name)[] Names { get; private set; } = [];

        public List<Step> Steps { get; } = [];

        public bool MustGoOn { get; set; }

        public void SetUsualPatienceWith(long playerId)
        {
        }

        public void HostAnswersJoiner(long playerId, JoinRules.Answer answer) => Answers[playerId] = answer;

        public void HostTellsToGoAway(long playerId, string reason) => SentAway[playerId] = reason;

        public void HostTellsToShowLobby(long playerId) => SentToLobby.Add(playerId);

        public void HostTellsToShowNames(long[] playerIds, string[] names) => Names = [.. playerIds.Zip(names)];

        public void HostTellsToBeginRaid() => Steps.Add(Step.RaidBegins);

        public void HostTellsToShowRaidEnd(string reason) => Steps.Add(Step.RaidEnds);

        public void HostTellsToForgetOldRaid() => Steps.Add(Step.OldRaidGoes);

        public void GoOnLater() => MustGoOn = true;
    }
}
