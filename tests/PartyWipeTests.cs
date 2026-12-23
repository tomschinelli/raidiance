using Raidiance.Raiders;

namespace Raidiance.Tests;

public class PartyWipeTests
{
    private readonly PartyWipe _wipe = new();

    [Fact]
    public void A_lone_Raider_who_is_Downed_is_a_wipe()
    {
        Assert.True(_wipe.Tick([Downed()]));
    }

    [Fact]
    public void A_Party_with_one_Raider_standing_is_not_wiped_out()
    {
        Assert.False(_wipe.Tick([Downed(), Standing(), Downed()]));
        Assert.True(_wipe.Tick([Downed(), Downed(), Downed()]));
    }

    [Fact]
    public void A_Raid_without_Raiders_is_not_wiped_out()
    {
        Assert.False(_wipe.Tick([]));
    }

    [Fact]
    public void A_wipe_is_noticed_once()
    {
        TestCharacter[] party = [Downed(), Downed()];

        Assert.True(_wipe.Tick(party));
        Assert.False(_wipe.Tick(party));
    }

    [Fact]
    public void The_last_standing_Raider_leaving_is_a_wipe()
    {
        var downed = Downed();
        Assert.False(_wipe.Tick([downed, Standing()]));

        Assert.True(_wipe.Tick([downed]));
    }

    [Fact]
    public void After_a_Raider_joins_a_wiped_out_Party_it_can_be_wiped_out_again()
    {
        var downed = Downed();
        var joiner = Standing();
        Assert.True(_wipe.Tick([downed]));
        Assert.False(_wipe.Tick([downed, joiner]));

        joiner.IsDowned = true;

        Assert.True(_wipe.Tick([downed, joiner]));
    }

    private static TestCharacter Downed() => new() { IsDowned = true };

    private static TestCharacter Standing() => new();
}
