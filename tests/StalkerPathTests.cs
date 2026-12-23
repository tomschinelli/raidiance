using Godot;
using Raidiance.Enemies;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Tests;

/// <summary>Where a Stalker walks, with a body that slides along whatever is in its way as it does in the game.</summary>
public class StalkerPathTests
{
    private const float BodyRadius = 14;

    private readonly TestSurroundings _surroundings = new();
    private readonly LevelOverseer _levelOverseer;
    private readonly StalkerMind _mind;

    private TestCharacter _stalker = new()
    {
        FieldOfViewInDegrees = StalkerMind.FieldOfViewInDegrees,
        IsLightAverse = true,
    };

    public StalkerPathTests()
        : this(seed: 1)
    {
    }

    private StalkerPathTests(int seed)
    {
        _levelOverseer = new LevelOverseer(_surroundings);
        _mind = new StalkerMind(_levelOverseer, new Paths(_surroundings), startingSpot: Vector2.Zero, new Random(seed), new StrikeTurns(), strikes: false);
    }

    [Fact]
    public void It_walks_around_a_wall_to_a_Sighting_behind_it()
    {
        _surroundings.AddBox(x: 5, y: -6, width: 1, height: 9);
        SenseShotAt(10, 0);

        AssertComesTo(10, 0, Walk(seconds: 5));
    }

    [Fact]
    public void It_finds_its_way_back_around_a_wall()
    {
        _surroundings.AddBox(x: 6, y: -6, width: 1, height: 12);
        _stalker = _stalker with { Centre = At(15, 0) };

        Walk(seconds: 8);

        AssertIsBackHome();
    }

    [Fact]
    public void Something_moved_out_of_the_near_gap_makes_it_turn_back_and_take_that()
    {
        CloseInWithTwoGaps();
        _surroundings.AddBox(x: 5, y: -1, width: 1, height: 2);
        SenseShotAt(10, 0);
        Walk(seconds: 0.5f);
        Assert.True(_stalker.Centre.Y > Tiles.ToPixels(1));

        _surroundings.RemoveLastBox();
        _surroundings.AddBox(x: 5, y: -20, width: 1, height: 2);

        var spots = Walk(seconds: 2.5f);
        AssertComesTo(10, 0, spots);
        Assert.All(spots, spot => Assert.True(spot.Y < Tiles.ToPixels(5)));
    }

    [Fact]
    public void Something_moved_into_the_near_gap_makes_it_take_the_far_one()
    {
        CloseInWithTwoGaps();
        SenseShotAt(10, 0);
        Walk(seconds: 0.4f);
        Assert.InRange(_stalker.Centre.Y, -Tiles.ToPixels(1), Tiles.ToPixels(1));

        _surroundings.AddBox(x: 5, y: -1, width: 1, height: 2);

        var spots = Walk(seconds: 5);
        AssertComesTo(10, 0, spots);
        Assert.Contains(spots, spot => spot.Y > Tiles.ToPixels(8));
    }

    [Fact]
    public void Once_the_only_way_to_a_Sighting_opens_it_goes_there_after_all()
    {
        CloseInWithTwoGaps();
        _surroundings.AddBox(x: 5, y: 9, width: 1, height: 2);
        _surroundings.AddBox(x: 5, y: -1, width: 1, height: 2);
        SenseShotAt(10, 0);
        Assert.All(Walk(seconds: 4), spot => Assert.True(spot.X < Tiles.ToPixels(5)));

        _surroundings.RemoveLastBox();

        AssertComesTo(10, 0, Walk(seconds: 4));
    }

    [Fact]
    public void Light_switched_on_in_its_way_makes_it_walk_around()
    {
        SenseShotAt(12, 0);
        Walk(seconds: 0.2f);
        _surroundings.Add(new TestLight { Centre = At(6, 0.5f), ReachInTiles = 3 });

        var spots = Walk(seconds: 3);

        AssertComesTo(12, 0, spots);
        AssertStaysInTheDark(spots);
    }

    [Fact]
    public void Light_switched_off_while_it_walks_around_lets_it_go_straight_on()
    {
        var light = new TestLight { Centre = At(8, 0), ReachInTiles = 4 };
        _surroundings.Add(light);
        SenseShotAt(16, 0);
        Walk(seconds: 0.5f);

        _surroundings.Remove(light);

        var spots = Walk(seconds: 2.4f);
        Assert.All(spots, spot => Assert.InRange(Mathf.Abs(spot.Y), 0, Tiles.ToPixels(3)));
        AssertComesTo(16, 0, spots);
    }

    [Fact]
    public void It_crosses_Light_when_there_is_no_other_way()
    {
        ShutInCorridor();
        _surroundings.Add(new TestLight { Centre = At(6, 0), ReachInTiles = 3 });
        SenseShotAt(12, 0);

        var spots = Walk(seconds: 3);

        AssertComesTo(12, 0, spots);
        Assert.Contains(spots, spot => _levelOverseer.IsExposed(spot));
    }

    [Fact]
    public void It_goes_back_to_its_starting_spot_through_Light_when_there_is_no_other_way()
    {
        ShutInCorridor();
        _surroundings.Add(new TestLight { Centre = At(8, 0), ReachInTiles = 3 });
        _stalker = _stalker with { Centre = At(15, 0) };

        Walk(seconds: 5);

        AssertIsBackHome();
    }

    [Theory]
    [InlineData(3)]
    [InlineData(3.5f)]
    public void It_gets_home_through_Light_close_to_its_starting_spot(float lightAtX)
    {
        ShutInCorridor();
        _surroundings.Add(new TestLight { Centre = At(lightAtX, 0), ReachInTiles = 2 });
        _stalker = _stalker with { Centre = At(12, 0) };

        Walk(seconds: 10);

        AssertStaysInTheDark(Walk(seconds: 10));
        AssertIsBackHome();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.3f)]
    [InlineData(-1)]
    public void It_walks_around_a_Hurt_Radius_even_to_Search(float lightAtY)
    {
        _surroundings.Add(HurtingLight(6, lightAtY, reach: 8, hurtRadius: 3));
        SenseShotAt(12, 0);

        var spots = Walk(seconds: 4);

        AssertComesTo(12, 0, spots);
        AssertNeverHurt(spots);
    }

    [Fact]
    public void It_does_not_walk_into_a_Hurt_Radius_even_when_there_is_no_other_way()
    {
        ShutInCorridor();
        _surroundings.Add(HurtingLight(6, 0, reach: 4, hurtRadius: 2.5f));
        SenseShotAt(12, 0);

        var spots = Walk(seconds: 15);

        AssertNeverHurt(spots);
        Assert.Contains(spots, spot => spot.X > Tiles.ToPixels(2));
    }

    [Fact]
    public void A_Hurt_Radius_switched_on_right_in_front_of_it_stops_it_at_once()
    {
        SenseShotAt(12, 0);
        Walk(seconds: 0.5f);
        _surroundings.Add(HurtingLight(_stalker.Centre.X / Tiles.PixelsPerTile + 3.05f, 0, reach: 4, hurtRadius: 3));

        var spots = Walk(seconds: 5);

        AssertNeverHurt(spots);
        AssertComesTo(12, 0, spots);
    }

    [Fact]
    public void A_Sighting_inside_a_Hurt_Radius_is_Searched_from_outside()
    {
        _surroundings.Add(HurtingLight(10, 0, reach: 5, hurtRadius: 3));
        SenseShotAt(10, 0);

        var spots = Walk(seconds: 15);

        AssertNeverHurt(spots);
        Assert.Contains(spots, spot => spot.DistanceTo(At(10, 0)) < Tiles.ToPixels(4));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_Light_Source_switched_on_over_it_while_it_wanders_makes_it_leave_the_Light(float secondsBefore)
    {
        Walk(secondsBefore);
        _surroundings.Add(new TestLight { Centre = _stalker.Centre + At(1, 0), ReachInTiles = 6 });

        var spots = Walk(seconds: 4);

        AssertStaysInTheDark(spots[90..]);
    }

    [Fact]
    public void A_Light_Source_switched_on_over_it_while_it_Searches_makes_it_leave_the_Light()
    {
        SenseShotAt(0, 0);
        Walk(seconds: 2);
        _surroundings.Add(new TestLight { ReachInTiles = 7 });

        var spots = Walk(seconds: 4);

        Assert.NotNull(_mind.Sighting);
        AssertStaysInTheDark(spots[150..]);
    }

    [Fact]
    public void Switched_on_right_over_it_a_Hurt_Radius_is_left_without_going_deeper()
    {
        _surroundings.Add(HurtingLight(1, 0, reach: 7, hurtRadius: 4));

        var spots = Walk(seconds: 3);

        Assert.All(spots.Zip(spots.Skip(1)), step =>
            Assert.True(_levelOverseer.HurtAt(step.Second) <= _levelOverseer.HurtAt(step.First) + 0.001f));
        Assert.False(_levelOverseer.IsExposed(_stalker.Centre));
    }

    [Fact]
    public void Leaving_the_Light_around_its_Raider_it_goes_around_walls_and_a_Hurt_Radius()
    {
        var raider = new TestCharacter { Centre = At(-2, 0) };
        _surroundings.Add(HurtingLight(-2, 0, reach: 8, hurtRadius: 1.5f));
        _surroundings.Add(HurtingLight(3, 0, reach: 2, hurtRadius: 2));
        _surroundings.AddLowBox(x: 1, y: 2, width: 3, height: 1);
        _stalker = _stalker with { Aim = Mathf.Pi };

        var spots = Walk(seconds: 3, raider);

        AssertNeverHurt(spots);
        Assert.False(_levelOverseer.IsExposed(_stalker.Centre));
        Assert.Same(raider, _mind.Noticed);
    }

    [Fact]
    public void Chasing_its_Raider_it_goes_around_a_pillar_in_its_way()
    {
        var raider = LitRaiderAt(20, 0);
        _surroundings.AddLowBox(x: 8, y: -1, width: 2, height: 2);

        Walk(seconds: 3.5f, raider);

        Assert.Same(raider, _mind.Noticed);
        AssertCirclesCloseTo(raider);
    }

    [Fact]
    public void Chasing_its_Raider_it_does_not_get_stuck_in_a_dead_end()
    {
        var raider = LitRaiderAt(20, 0);
        _surroundings.AddLowBox(x: 8, y: -4, width: 1, height: 8);
        _surroundings.AddLowBox(x: 1, y: -5, width: 8, height: 1);
        _surroundings.AddLowBox(x: 1, y: 4, width: 8, height: 1);
        _stalker = _stalker with { Centre = At(5, 0) };

        Walk(seconds: 6, raider);

        AssertCirclesCloseTo(raider);
    }

    [Fact]
    public void Chasing_its_Raider_it_goes_around_another_Light()
    {
        var raider = LitRaiderAt(20, 0);
        _surroundings.Add(HurtingLight(9, 0.5f, reach: 4, hurtRadius: 3));

        var spots = Walk(seconds: 5, raider);

        AssertStaysInTheDark(spots);
        AssertCirclesCloseTo(raider);
    }

    [Fact]
    public void The_brief_Light_of_Shots_does_not_keep_it_from_a_Raider_in_Darkness()
    {
        var raider = new TestCharacter { Centre = At(8, 0) };
        var flash = new TestLight { Centre = raider.Centre, ReachInTiles = 5, IsBrief = true };
        for (var shot = 0; shot < 10; shot++)
        {
            SenseShotAt(8, 0);
            _surroundings.Add(flash);
            Walk(seconds: 0.3f, raider);
            _surroundings.Remove(flash);
            Walk(seconds: 0.05f, raider);
        }

        Assert.InRange(_stalker.Centre.DistanceTo(raider.Centre), 0, Tiles.ToPixels(2.2f));
    }

    /// <summary>One picked layout misses the ones in which it turns back forever.</summary>
    [Fact]
    public void It_gets_home_wherever_the_Light_on_its_way_is()
    {
        var failed =
            from halfTiles in Enumerable.Range(0, 17)
            from reach in new[] { 1.5f, 2, 2.5f, 3 }
            from seed in Enumerable.Range(1, 4)
            where !new StalkerPathTests(seed).GetsHomePast(lightAtX: halfTiles / 2f, reach)
            select $"Light at {halfTiles / 2f} with reach {reach}, seed {seed}";

        Assert.Empty(failed);
    }

    [Fact]
    public void The_brief_Light_of_Shots_does_not_disturb_its_wandering()
    {
        var undisturbed = new StalkerPathTests().Walk(seconds: 10);

        _surroundings.Add(new TestLight { ReachInTiles = 20, IsBrief = true });

        Assert.Equal(undisturbed, Walk(seconds: 10));
    }

    private bool GetsHomePast(float lightAtX, float reach)
    {
        ShutInCorridor();
        _surroundings.Add(new TestLight { Centre = At(lightAtX, 0), ReachInTiles = reach });
        _stalker = _stalker with { Centre = At(12, 0) };

        Walk(seconds: 20);

        return Walk(seconds: 20).All(spot => IsHome(spot) && !_levelOverseer.IsExposed(spot));
    }

    private static Vector2 At(float x, float y) => new(Tiles.ToPixels(x), Tiles.ToPixels(y));

    private static TestLight HurtingLight(float x, float y, float reach, float hurtRadius) => new()
    {
        Centre = At(x, y),
        ReachInTiles = reach,
        HurtRadiusInTiles = hurtRadius,
        HurtPerSecondAtCentre = 1,
    };

    private TestCharacter LitRaiderAt(float x, float y)
    {
        var raider = new TestCharacter { Centre = At(x, y) };
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 2 });
        return raider;
    }

    /// <summary>A Room with a wall across at x 5, which has a gap at y -1 to 1 and another at 9 to 11.</summary>
    private void CloseInWithTwoGaps()
    {
        _surroundings.AddBox(x: -4, y: -9, width: 20, height: 1);
        _surroundings.AddBox(x: -4, y: 12, width: 20, height: 1);
        _surroundings.AddBox(x: -4, y: -8, width: 1, height: 20);
        _surroundings.AddBox(x: 15, y: -8, width: 1, height: 20);
        _surroundings.AddBox(x: 5, y: -8, width: 1, height: 7);
        _surroundings.AddBox(x: 5, y: 1, width: 1, height: 8);
        _surroundings.AddBox(x: 5, y: 11, width: 1, height: 1);
    }

    /// <summary>Two tiles wide, and long enough to leave a dark spot around the starting spot next to any Light.</summary>
    private void ShutInCorridor()
    {
        _surroundings.AddBox(x: -7, y: -2, width: 27, height: 1);
        _surroundings.AddBox(x: -7, y: 1, width: 27, height: 1);
        _surroundings.AddBox(x: -7, y: -1, width: 1, height: 2);
        _surroundings.AddBox(x: 19, y: -1, width: 1, height: 2);
    }

    private void SenseShotAt(float x, float y) => _mind.Sense(new NoiseMade(At(x, y), LoudnessInTiles: 50));

    private static void AssertComesTo(float x, float y, List<Vector2> spots) =>
        Assert.InRange(spots.Min(spot => spot.DistanceTo(At(x, y))), 0, BodyRadius);

    private void AssertIsBackHome() => Assert.True(IsHome(_stalker.Centre));

    private static bool IsHome(Vector2 spot) => spot.Length() <= Tiles.ToPixels(DarkSpots.WithinInTiles);

    private void AssertCirclesCloseTo(TestCharacter raider) =>
        Assert.InRange(_stalker.Centre.DistanceTo(raider.Centre), Tiles.ToPixels(2), Tiles.ToPixels(3.5f));

    private void AssertStaysInTheDark(List<Vector2> spots) =>
        Assert.All(spots, spot => Assert.False(_levelOverseer.IsExposed(spot)));

    private void AssertNeverHurt(List<Vector2> spots) =>
        Assert.All(spots, spot => Assert.Equal(0, _levelOverseer.HurtAt(spot)));

    private List<Vector2> Walk(float seconds, params ICharacter[] raiders)
    {
        var walked = _mind.Walk(_stalker, seconds, raiders, Slide);
        _stalker = walked.LastOrDefault(_stalker);
        return [.. walked.Select(stalker => stalker.Centre)];
    }

    private Vector2 Slide(Vector2 start, Vector2 step)
    {
        Vector2[] tries = [start + step, start with { X = start.X + step.X }, start with { Y = start.Y + step.Y }];
        return tries.Where(to => !_surroundings.Obstacles.Any(obstacle => obstacle.IsWithin(to, BodyRadius))).DefaultIfEmpty(start).First();
    }
}
