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

    [Fact]
    public void After_a_stagger_it_retreats_from_the_Raider_for_a_couple_of_seconds_and_then_comes_back()
    {
        var raider = LitRaiderAt(tilesAway: 5);
        _mind.Stagger(raider);

        var retreat = _mind.Walk(Stalker(), StalkerMind.StaggerSeconds + 2, [raider]);
        var after = _mind.Walk(retreat[^1], 3, [raider]);

        Assert.True(TilesBetween(retreat[^1], raider) > 8);
        Assert.True(TilesBetween(after[^1], raider) < 3);
    }

    [Fact]
    public void Shot_from_the_Darkness_it_retreats_too_before_it_Searches_where_the_Raider_stood()
    {
        var shooter = new TestCharacter { Centre = new Vector2(Tiles.ToPixels(8), 0) };
        _mind.Stagger(shooter);

        var retreat = _mind.Walk(Stalker(), StalkerMind.StaggerSeconds + 1.5f, [shooter]);
        var after = _mind.Walk(retreat[^1], 4, [shooter]);

        Assert.True(TilesBetween(retreat[^1], shooter) > 11);
        Assert.Contains(after, stalker => TilesBetween(stalker, shooter) < 3);
    }

    [Fact]
    public void Out_in_the_Light_when_it_is_hit_it_retreats_into_the_dark()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 10 });
        var raider = LitRaiderAt(tilesAway: 5);
        _mind.Stagger(raider);

        var retreat = _mind.Walk(Stalker(), StalkerMind.StaggerSeconds + 3, [raider]);

        Assert.All(retreat[^60..], stalker => Assert.True(stalker.Centre.Length() > Tiles.ToPixels(10)));
        Assert.True(_mind.IsRetreating);
    }

    [Fact]
    public void Cornered_by_a_wall_it_does_not_get_past_the_Raider_to_retreat()
    {
        _surroundings.AddWallAt(x: -30);
        var raider = LitRaiderAt(tilesAway: 2);
        _surroundings.AddBox(x: -3, y: -2, width: 30, height: 1);
        _surroundings.AddBox(x: -3, y: 1, width: 30, height: 1);
        _mind.Stagger(raider);

        var retreat = _mind.Walk(Stalker(), StalkerMind.StaggerSeconds + 1.5f, [raider]);

        Assert.All(retreat, stalker => Assert.True(stalker.Centre.X < raider.Centre.X));
    }

    [Fact]
    public void Steady_Light_drives_it_back_into_the_dark_at_once_and_it_comes_back()
    {
        var raider = LitRaiderAt(tilesAway: 12);
        _mind.Decide(Stalker(), [raider], Tick);
        _surroundings.Add(new TestLight { Centre = new Vector2(1, 0), ReachInTiles = 5, HurtRadiusInTiles = 3, HurtPerSecondAtCentre = 1 });

        var retreat = _mind.Walk(Stalker(), 2, [raider]);
        Assert.NotEqual(Vector2.Zero, retreat[0].Centre);
        Assert.True(_mind.IsRetreating);
        Assert.False(_mind.IsStaggered);
        Assert.All(retreat[^30..], stalker => Assert.InRange(stalker.Centre.Length() / Tiles.PixelsPerTile, 5, 7));

        var after = _mind.Walk(retreat[^1], 4, [raider]);
        Assert.Contains(after, stalker => TilesBetween(stalker, raider) < 3);
    }

    private static float TilesBetween(TestCharacter one, TestCharacter other) =>
        one.Centre.DistanceTo(other.Centre) / Tiles.PixelsPerTile;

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
