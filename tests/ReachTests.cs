using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class ReachTests
{
    private static readonly Vector2 Raider = new(320, 320);

    [Fact]
    public void Nothing_is_chosen_when_nothing_is_in_reach()
    {
        var farAway = new TestUsable(Raider + new Vector2(64, 0), Usage.Switch);

        Assert.Null(Reach.Choose(Raider, [farAway]));
    }

    [Fact]
    public void A_switchable_Light_Source_in_reach_is_chosen()
    {
        var lightSource = new TestUsable(Raider + new Vector2(40, 0), Usage.Switch);

        Assert.Same(lightSource, Reach.Choose(Raider, [lightSource]));
    }

    [Fact]
    public void An_always_on_Light_Source_offers_nothing_and_is_never_chosen()
    {
        var alwaysOn = new TestUsable(Raider + new Vector2(20, 0), offers: null);
        var switchable = new TestUsable(Raider + new Vector2(40, 0), Usage.Switch);

        Assert.Same(switchable, Reach.Choose(Raider, [alwaysOn, switchable]));
    }

    [Fact]
    public void Of_two_things_in_reach_the_nearer_is_chosen()
    {
        var farther = new TestUsable(Raider + new Vector2(0, 40), Usage.Switch);
        var nearer = new TestUsable(Raider + new Vector2(-30, 0), Usage.Switch);

        Assert.Same(nearer, Reach.Choose(Raider, [farther, nearer]));
    }

    [Fact]
    public void Reviving_comes_before_anything_nearer()
    {
        var nearer = new TestUsable(Raider + new Vector2(10, 0), Usage.Switch);
        var downed = new TestUsable(Raider + new Vector2(40, 0), Usage.Revive);

        Assert.Same(downed, Reach.Choose(Raider, [nearer, downed]));
    }

    private sealed class TestUsable(Vector2 centre, Usage? offers) : IUsable
    {
        public Vector2 Centre => centre;

        public Usage? Offers => offers;

        public void Use()
        {
        }
    }
}
