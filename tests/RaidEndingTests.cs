using Raidiance.Sight;

namespace Raidiance.Tests;

public class RaidEndingTests
{
    private const float Tick = 0.25f;

    private readonly RaidEnding _ending = new();

    [Fact]
    public void A_lone_Raider_who_is_Downed_ends_the_Raid()
    {
        _ending.Tick([Downed()], Tick);

        Assert.Equal(RaidResult.PartyWipedOut, _ending.Result);
    }

    [Fact]
    public void The_Raid_goes_on_while_one_Raider_stands()
    {
        _ending.Tick([Downed(), Standing(), Downed()], Tick);
        Assert.Null(_ending.Result);

        _ending.Tick([Downed(), Downed(), Downed()], Tick);
        Assert.Equal(RaidResult.PartyWipedOut, _ending.Result);
    }

    [Fact]
    public void A_Raid_without_Raiders_goes_on()
    {
        _ending.Tick([], Tick);

        Assert.Null(_ending.Result);
    }

    [Fact]
    public void The_last_standing_Raider_leaving_is_a_wipe()
    {
        var downed = Downed();
        _ending.Tick([downed, Standing()], Tick);
        Assert.Null(_ending.Result);

        _ending.Tick([downed], Tick);

        Assert.Equal(RaidResult.PartyWipedOut, _ending.Result);
    }

    [Fact]
    public void Defeating_the_Boss_wins_also_with_Raiders_Downed()
    {
        _ending.DefeatBoss();
        _ending.Tick([Downed(), Standing()], Tick);

        Assert.Equal(RaidResult.BossDefeated, _ending.Result);
    }

    [Fact]
    public void A_win_beats_a_wipe_in_the_same_tick()
    {
        var last = Standing();
        _ending.Tick([last], Tick);

        last.IsDowned = true;
        _ending.DefeatBoss();
        _ending.Tick([last], Tick);

        Assert.Equal(RaidResult.BossDefeated, _ending.Result);
    }

    [Fact]
    public void A_win_after_a_wipe_changes_nothing()
    {
        _ending.Tick([Downed()], Tick);

        _ending.DefeatBoss();
        _ending.Tick([Downed()], Tick);

        Assert.Equal(RaidResult.PartyWipedOut, _ending.Result);
    }

    [Fact]
    public void A_wipe_after_a_win_changes_nothing()
    {
        _ending.DefeatBoss();
        _ending.Tick([Standing()], Tick);

        _ending.Tick([Downed()], Tick);

        Assert.Equal(RaidResult.BossDefeated, _ending.Result);
    }

    [Fact]
    public void The_Raid_is_over_once_everyone_has_seen_the_result_for_5_seconds()
    {
        ICharacter[] party = [Downed()];
        _ending.Tick(party, Tick);

        for (var seconds = Tick; seconds < 5; seconds += Tick)
        {
            _ending.Tick(party, Tick);
            Assert.False(_ending.IsOver);
        }

        _ending.Tick(party, Tick);
        Assert.True(_ending.IsOver);
    }

    [Fact]
    public void A_Raider_who_stands_again_after_a_wipe_changes_nothing()
    {
        var raider = Downed();
        _ending.Tick([raider], Tick);

        // A Revive that was almost done finishes.
        raider.IsDowned = false;
        for (var seconds = Tick; seconds < 5; seconds += Tick)
        {
            _ending.Tick([raider], Tick);
            Assert.False(_ending.IsOver);
        }

        _ending.Tick([raider], Tick);

        Assert.True(_ending.IsOver);
        Assert.Equal(RaidResult.PartyWipedOut, _ending.Result);
    }

    [Fact]
    public void A_Raid_without_a_result_is_never_over()
    {
        for (var seconds = 0f; seconds < 20; seconds += Tick)
        {
            _ending.Tick([Standing()], Tick);
            Assert.False(_ending.IsOver);
        }
    }

    private static TestCharacter Downed() => new() { IsDowned = true };

    private static TestCharacter Standing() => new();
}
