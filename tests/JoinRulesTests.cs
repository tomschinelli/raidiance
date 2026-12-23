using Raidiance.Connecting;

namespace Raidiance.Tests;

public class JoinRulesTests
{
    private static readonly JoinRules.Host InLobby = new("1.0", SkipsLobby: false, RaidPhase.None);
    private static readonly JoinRules.Host InRaid = new("1.0", SkipsLobby: false, RaidPhase.Running);
    private static readonly JoinRules.Host WithoutLobby = new("1.0", SkipsLobby: true, RaidPhase.Running);

    [Fact]
    public void Someone_with_the_same_version_joins_the_Lobby()
    {
        Assert.Null(JoinRules.ReasonToRefuse(InLobby, new("1.0", SkipsLobby: false)));
    }

    [Fact]
    public void Someone_with_another_version_is_refused()
    {
        Assert.Equal("Your version does not match the host's", JoinRules.ReasonToRefuse(InLobby, new("0.9", SkipsLobby: false)));
    }

    [Fact]
    public void A_wrong_version_is_the_reason_also_when_a_Raid_runs()
    {
        Assert.Equal("Your version does not match the host's", JoinRules.ReasonToRefuse(InRaid, new("0.9", SkipsLobby: false)));
    }

    [Fact]
    public void Nobody_from_the_menu_joins_a_running_Raid()
    {
        Assert.Equal("A Raid is running, try again when it is over", JoinRules.ReasonToRefuse(InRaid, new("1.0", SkipsLobby: false)));
        Assert.Equal("A Raid is running, try again when it is over", JoinRules.ReasonToRefuse(WithoutLobby, new("1.0", SkipsLobby: false)));
    }

    [Theory]
    [InlineData(RaidPhase.Starting, "A Raid is starting, try again when it is over")]
    [InlineData(RaidPhase.Ending, "The last Raid is still ending, try again in a moment")]
    [InlineData(RaidPhase.EndingBeforeNext, "A Raid is starting, try again when it is over")]
    public void Nobody_joins_while_the_Host_waits_in_the_Lobby_and_the_reason_says_what_for(RaidPhase raid, string reason)
    {
        Assert.Equal(reason, JoinRules.ReasonToRefuse(InLobby with { Raid = raid }, new("1.0", SkipsLobby: false)));
    }

    [Fact]
    public void A_launch_option_joins_the_Raid_of_a_launch_option_Host()
    {
        Assert.Null(JoinRules.ReasonToRefuse(WithoutLobby, new("1.0", SkipsLobby: true)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nobody_joins_once_the_Raid_has_a_result_also_not_with_a_launch_option(bool skipsLobby)
    {
        Assert.Equal("The last Raid is still ending, try again in a moment",
            JoinRules.ReasonToRefuse(WithoutLobby with { Raid = RaidPhase.Decided }, new("1.0", skipsLobby)));
    }

    [Fact]
    public void A_launch_option_does_not_join_the_running_Raid_of_a_menu_Host()
    {
        Assert.Equal("A Raid is running, try again when it is over", JoinRules.ReasonToRefuse(InRaid, new("1.0", SkipsLobby: true)));
    }

    [Fact]
    public void What_a_player_sends_arrives_as_it_was()
    {
        var sent = new JoinRules.Joiner("1.2.3", SkipsLobby: true);

        Assert.Equal(sent, JoinRules.Joiner.Read(sent.ToBytes()));
    }

    [Fact]
    public void Something_else_than_a_request_to_join_is_refused()
    {
        Assert.Null(JoinRules.Joiner.Read([1, 2, 3]));
        Assert.Null(JoinRules.Joiner.Read([0xFF, 0xFE]));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("A Raid is running")]
    public void What_the_Host_answers_arrives_as_it_was(string? reasonToRefuse)
    {
        var sent = new JoinRules.Answer(reasonToRefuse);

        Assert.Equal(sent, JoinRules.Answer.Read(sent.ToBytes()));
    }

    [Fact]
    public void Something_else_than_an_answer_lets_nobody_in()
    {
        Assert.Null(JoinRules.Answer.Read([1, 2, 3]));
    }
}
