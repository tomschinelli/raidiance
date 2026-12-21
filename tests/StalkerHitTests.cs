using Godot;
using Raidiance.Enemies;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class StalkerHitTests
{
    private const float Tick = StalkerWalk.Tick;

    private readonly TestSurroundings _surroundings = new();
    private readonly StalkerMind _mind;

    public StalkerHitTests() =>
        _mind = new StalkerMind(new LevelOverseer(_surroundings), new Paths(_surroundings), startingSpot: Vector2.Zero, new Random(Seed: 1));

    [Fact]
    public void A_Stalker_hit_by_a_Shot_stands_staggered_for_a_moment_and_then_goes_on()
    {
        var raider = LitRaiderAt(tilesAway: 10);
        _mind.Decide(Stalker(), [raider], Tick);

        _mind.Stagger(raider);
        var staggered = _mind.Walk(Stalker(), StalkerMind.StaggerSeconds - 0.1f, [raider]);
        var after = _mind.Walk(Stalker(), 0.5f, [raider]);

        Assert.Equal(Vector2.Zero, staggered[^1].Centre);
        Assert.NotEqual(Vector2.Zero, after[^1].Centre);
    }

    [Fact]
    public void Being_staggered_wears_off()
    {
        var raider = LitRaiderAt(tilesAway: 10);
        _mind.Stagger(raider);
        Assert.True(_mind.IsStaggered);

        _mind.Decide(Stalker(), [raider], StalkerMind.StaggerSeconds + Tick);

        Assert.False(_mind.IsStaggered);
    }

    [Fact]
    public void A_Raider_whose_Shot_hits_it_becomes_the_one_it_goes_for()
    {
        var near = LitRaiderAt(tilesAway: 5);
        var far = LitRaiderAt(tilesAway: 15, y: 40);
        _mind.Decide(Stalker(), [near, far], Tick);
        Assert.Same(near, _mind.Noticed);

        _mind.Stagger(far);
        _mind.Decide(Stalker(), [near, far], Tick);

        Assert.Same(far, _mind.Noticed);
    }

    [Fact]
    public void It_keeps_the_Raider_who_hit_it_while_a_nearer_one_is_in_view()
    {
        var near = LitRaiderAt(tilesAway: 5);
        var far = LitRaiderAt(tilesAway: 15, y: 40);
        _mind.Stagger(far);

        _mind.Walk(Stalker(), 2, [near, far]);

        Assert.Same(far, _mind.Noticed);
    }

    [Fact]
    public void A_Shot_from_the_Darkness_sends_it_to_Search_where_the_Raider_stood()
    {
        var shooter = new TestCharacter { Centre = new Vector2(Tiles.ToPixels(8), 0) };

        _mind.Stagger(shooter);
        _mind.Decide(Stalker(), [shooter], Tick);

        Assert.Null(_mind.Noticed);
        Assert.Equal(shooter.Centre, _mind.Sighting);
    }

    private static TestCharacter Stalker() => new()
    {
        FieldOfViewInDegrees = StalkerMind.FieldOfViewInDegrees,
        IsLightAverse = true,
    };

    private TestCharacter LitRaiderAt(float tilesAway, float y = 0)
    {
        var raider = new TestCharacter { Centre = new Vector2(Tiles.ToPixels(tilesAway), y) };
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 1 });
        return raider;
    }
}
