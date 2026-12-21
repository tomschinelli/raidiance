using Godot;
using Raidiance.Enemies;
using Raidiance.Levels;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class StalkerMindTests
{
    private const float Tick = 1 / 60f;
    private const float RaiderWidth = 28;

    private readonly TestSurroundings _surroundings = new();
    private readonly StalkerMind _mind;

    public StalkerMindTests() =>
        _mind = new StalkerMind(new LevelOverseer(_surroundings), startingSpot: Vector2.Zero, new Random(Seed: 1));

    [Fact]
    public void A_lit_Raider_in_front_is_noticed_however_far_away()
    {
        var raider = LitRaiderAt(tilesAway: 200);

        _mind.Decide(StalkerFacing(degrees: 0), [raider], Tick);

        Assert.Same(raider, _mind.Noticed);
    }

    [Fact]
    public void A_Raider_in_Darkness_is_not_noticed()
    {
        _mind.Decide(StalkerFacing(degrees: 0), [RaiderAt(tilesAway: 5)], Tick);

        Assert.Null(_mind.Noticed);
    }

    [Theory]
    [InlineData(59, true)]
    [InlineData(-59, true)]
    [InlineData(61, false)]
    [InlineData(-61, false)]
    [InlineData(180, false)]
    public void A_lit_Raider_is_noticed_only_within_120_degrees_in_front(float facingInDegrees, bool noticed)
    {
        _mind.Decide(StalkerFacing(facingInDegrees), [LitRaiderAt(tilesAway: 5)], Tick);

        Assert.Equal(noticed, _mind.Noticed is not null);
    }

    [Fact]
    public void A_lit_Raider_behind_a_wall_is_not_noticed()
    {
        _surroundings.AddWallAt(x: 80);

        _mind.Decide(StalkerFacing(degrees: 0), [LitRaiderAt(tilesAway: 5)], Tick);

        Assert.Null(_mind.Noticed);
    }

    [Fact]
    public void It_turns_to_the_Raider_it_noticed()
    {
        var raider = LitRaiderAt(tilesAway: 10);
        var rightAbove = raider.Centre + Vector2.Up * Tiles.ToPixels(10);

        var stalker = After(seconds: 1, StalkerFacing(degrees: 140) with { Centre = rightAbove }, raider);

        Assert.Equal(90, Mathf.RadToDeg(stalker.Aim), tolerance: 0.5f);
    }

    [Fact]
    public void It_comes_to_a_few_Raider_widths_away_and_no_closer()
    {
        var raider = LitRaiderAt(tilesAway: 10);

        var stalker = After(seconds: 5, StalkerFacing(degrees: 0), raider);

        Assert.InRange(stalker.Centre.DistanceTo(raider.Centre) / RaiderWidth, 2, 5);
    }

    [Fact]
    public void It_is_slightly_slower_than_a_Raider()
    {
        var stalker = After(seconds: 1, StalkerFacing(degrees: 0), LitRaiderAt(tilesAway: 20));

        Assert.InRange(stalker.Centre.X / Tiles.ToPixels(RaiderControls.TilesPerSecond), 0.7f, 0.95f);
    }

    [Fact]
    public void Knowing_of_no_Raider_it_wanders_around_its_starting_spot()
    {
        var spots = SpotsWithin(seconds: 120, StalkerFacing(degrees: 0));

        Assert.All(spots, spot => Assert.InRange(spot.Length(), 0, Tiles.ToPixels(Wandering.RadiusInTiles)));
        Assert.Contains(spots, spot => spot.X > Tiles.ToPixels(1));
        Assert.Contains(spots, spot => spot.X < Tiles.ToPixels(-1));
    }

    [Fact]
    public void It_wanders_out_of_Light()
    {
        var light = new TestLight { Centre = new Vector2(Tiles.ToPixels(3), 0), ReachInTiles = 2.5f };
        _surroundings.Add(light);

        var spots = SpotsWithin(seconds: 120, StalkerFacing(degrees: 0));

        Assert.All(spots, spot =>
            Assert.True(spot.DistanceTo(light.Centre) > Tiles.ToPixels(light.ReachInTiles)));
        Assert.Contains(spots, spot => spot.X < Tiles.ToPixels(-1));
    }

    [Fact]
    public void Away_from_its_starting_spot_it_goes_back_there_even_through_Light()
    {
        _surroundings.Add(new TestLight { Centre = new Vector2(Tiles.ToPixels(12), 0), ReachInTiles = 5 });

        var stalker = After(seconds: 10, StalkerFacing(degrees: 0) with { Centre = RaiderAt(tilesAway: 25).Centre });

        Assert.InRange(stalker.Centre.Length(), 0, Tiles.ToPixels(Wandering.RadiusInTiles));
    }

    [Fact]
    public void Held_up_by_something_it_wanders_elsewhere()
    {
        var stalker = StalkerFacing(degrees: 0);

        var headings = Enumerable.Range(0, 600)
            .Select(_ => _mind.Decide(stalker, [], Tick).Velocity.Normalized())
            .Where(heading => !heading.IsZeroApprox())
            .Distinct();

        Assert.InRange(headings.Count(), 2, 20);
    }

    [Fact]
    public void Where_everything_is_lit_it_stays_put()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 50 });

        Assert.All(SpotsWithin(seconds: 10, StalkerFacing(degrees: 0)), spot => Assert.Equal(Vector2.Zero, spot));
    }

    private List<Vector2> SpotsWithin(float seconds, TestCharacter stalker)
    {
        List<Vector2> spots = [];
        for (var tick = 0; tick < Mathf.RoundToInt(seconds / Tick); tick++)
        {
            stalker = After(Tick, stalker);
            spots.Add(stalker.Centre);
        }

        return spots;
    }

    /// <summary>Does what it decides for this long, with nothing to hold it up.</summary>
    private TestCharacter After(float seconds, TestCharacter stalker, params ICharacter[] raiders)
    {
        for (var tick = 0; tick < Mathf.RoundToInt(seconds / Tick); tick++)
        {
            var intent = _mind.Decide(stalker, raiders, Tick);
            stalker = stalker with { Centre = stalker.Centre + intent.Velocity * Tick, Aim = intent.Aim };
        }

        return stalker;
    }

    private static TestCharacter StalkerFacing(float degrees) => new()
    {
        Aim = Mathf.DegToRad(degrees),
        FieldOfViewInDegrees = StalkerMind.FieldOfViewInDegrees,
        IsLightAverse = true,
    };

    private static TestCharacter RaiderAt(float tilesAway) => new() { Centre = new Vector2(Tiles.ToPixels(tilesAway), 0) };

    private TestCharacter LitRaiderAt(float tilesAway)
    {
        var raider = RaiderAt(tilesAway);
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 1 });
        return raider;
    }
}
