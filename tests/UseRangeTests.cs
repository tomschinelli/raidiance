using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class UseRangeTests
{
    private static readonly Vector2 Raider = new(320, 320);

    [Fact]
    public void Nothing_is_chosen_when_nothing_is_in_range()
    {
        var farAway = new TestUsable(Raider + new Vector2(64, 0), Usage.Switch);

        Assert.Null(UseRange.Choose(Raider, [farAway]));
    }

    [Fact]
    public void A_switchable_Light_Source_in_range_is_chosen()
    {
        var lightSource = new TestUsable(Raider + new Vector2(40, 0), Usage.Switch);

        Assert.Same(lightSource, UseRange.Choose(Raider, [lightSource]));
    }

    [Fact]
    public void An_always_on_Light_Source_offers_nothing_and_is_never_chosen()
    {
        var alwaysOn = new TestUsable(Raider + new Vector2(20, 0), offers: null);
        var switchable = new TestUsable(Raider + new Vector2(40, 0), Usage.Switch);

        Assert.Same(switchable, UseRange.Choose(Raider, [alwaysOn, switchable]));
    }

    [Fact]
    public void Of_two_things_in_range_the_nearer_is_chosen()
    {
        var farther = new TestUsable(Raider + new Vector2(0, 40), Usage.Switch);
        var nearer = new TestUsable(Raider + new Vector2(-30, 0), Usage.Switch);

        Assert.Same(nearer, UseRange.Choose(Raider, [farther, nearer]));
    }

    [Fact]
    public void Reviving_comes_before_anything_nearer()
    {
        var nearer = new TestUsable(Raider + new Vector2(10, 0), Usage.Switch);
        var downed = new TestUsable(Raider + new Vector2(40, 0), Usage.Revive);

        Assert.Same(downed, UseRange.Choose(Raider, [nearer, downed]));
    }

    [Fact]
    public void A_thing_right_at_the_edge_of_the_range_is_chosen()
    {
        var atTheEdge = new TestUsable(Raider + new Vector2(48, 0), Usage.Switch);

        Assert.Same(atTheEdge, UseRange.Choose(Raider, [atTheEdge]));
    }

    [Fact]
    public void The_host_still_uses_the_prompted_thing_when_the_Raider_has_moved_on_a_little_since()
    {
        var atTheEdge = new TestUsable(Raider + new Vector2(48, 0), Usage.Switch);
        var whereTheHostHasIt = Raider + new Vector2(-16, 0);

        Assert.True(UseRange.MayStillUse(whereTheHostHasIt, atTheEdge));
    }

    [Fact]
    public void The_host_does_not_use_a_thing_that_is_well_out_of_range()
    {
        var farAway = new TestUsable(Raider + new Vector2(160, 0), Usage.Switch);

        Assert.False(UseRange.MayStillUse(Raider, farAway));
    }

    [Fact]
    public void The_host_does_not_use_a_thing_that_offers_nothing()
    {
        var alwaysOn = new TestUsable(Raider + new Vector2(20, 0), offers: null);

        Assert.False(UseRange.MayStillUse(Raider, alwaysOn));
    }

    private sealed class TestUsable(Vector2 centre, Usage? offers) : IUsable
    {
        public Vector2 Centre => centre;

        public Usage? Offers => offers;

        public void BeUsedByOnHost(Raider raider)
        {
        }
    }
}
