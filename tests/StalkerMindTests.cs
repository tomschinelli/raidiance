using Godot;
using Raidiance.Enemies;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class StalkerMindTests
{
    private const float Tick = StalkerWalk.Tick;
    private const float RaiderWidth = 28;

    private static readonly TestStalkerNumbers Numbers = new()
    {
        TilesPerSecond = Raider.TilesPerSecond * 0.85f,
        ChasingTilesPerSecond = Raider.TilesPerSecond * 1.1f,
        SearchSeconds = 8,
    };

    private readonly TestSurroundings _surroundings = new();
    private readonly StalkerMind _mind;

    public StalkerMindTests() =>
        _mind = new StalkerMind(new LevelOverseer(_surroundings), new Paths(_surroundings), startingSpot: Vector2.Zero, new Random(Seed: 1), new StalkerStrikeTurns(), Numbers, strikes: false);

    [Fact]
    public void A_lit_Raider_in_front_is_noticed_however_far_away()
    {
        var raider = _surroundings.AddLitRaider(x: 200);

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
        _mind.Decide(StalkerFacing(facingInDegrees), [_surroundings.AddLitRaider(x: 5)], Tick);

        Assert.Equal(noticed, _mind.Noticed is not null);
    }

    [Fact]
    public void A_lit_Raider_behind_a_wall_is_not_noticed()
    {
        _surroundings.AddWallAt(x: 80);

        _mind.Decide(StalkerFacing(degrees: 0), [_surroundings.AddLitRaider(x: 5)], Tick);

        Assert.Null(_mind.Noticed);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void A_Raider_in_Darkness_behind_it_is_noticed_only_within_2_to_3_Raider_widths(
        float raiderWidthsAway, bool noticed)
    {
        var raider = RaiderAt(raiderWidthsAway * RaiderWidth / Tiles.PixelsPerTile);

        _mind.Decide(StalkerFacing(degrees: 180), [raider], Tick);

        Assert.Equal(noticed, _mind.Noticed is not null);
    }

    [Fact]
    public void A_Raider_walking_up_behind_it_in_Light_goes_unnoticed_until_it_Senses_them()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 20 });
        var stalker = StalkerFacing(degrees: 180);

        var noticedAt = Enumerable.Range(0, 100).Select(step => 10 - step * 0.1f).First(tilesAway =>
        {
            _mind.Decide(stalker, [RaiderAt(tilesAway)], seconds: 0);
            return _mind.Noticed is not null;
        });

        Assert.InRange(Tiles.ToPixels(noticedAt) / RaiderWidth, 2, 3);
    }

    [Fact]
    public void It_notices_the_nearest_Raider_it_sees_or_Senses()
    {
        var seen = _surroundings.AddLitRaider(x: 5);
        var sensed = RaiderAt(tilesAway: -2);

        _mind.Decide(StalkerFacing(degrees: 0), [seen, sensed], Tick);

        Assert.Same(sensed, _mind.Noticed);
    }

    [Fact]
    public void It_keeps_its_Raider_when_another_comes_nearer()
    {
        var kept = _surroundings.AddLitRaider(x: 10);
        _mind.Decide(StalkerFacing(degrees: 0), [kept], Tick);

        _mind.Decide(StalkerFacing(degrees: 0), [_surroundings.AddLitRaider(x: 5), kept], Tick);

        Assert.Same(kept, _mind.Noticed);
    }

    [Fact]
    public void Once_it_loses_track_of_its_Raider_it_notices_the_nearest_other()
    {
        _mind.Decide(StalkerFacing(degrees: 0), [_surroundings.AddLitRaider(x: 10)], Tick);
        var hidden = RaiderAt(tilesAway: 20);
        var nearest = _surroundings.AddLitRaider(x: 12);

        _mind.Decide(StalkerFacing(degrees: 0), [hidden, _surroundings.AddLitRaider(x: 15), nearest], Tick);

        Assert.Same(nearest, _mind.Noticed);
    }

    [Fact]
    public void It_forgets_a_Raider_who_left_the_Raid()
    {
        _mind.Decide(StalkerFacing(degrees: 0), [_surroundings.AddLitRaider(x: 10)], Tick);

        _mind.Decide(StalkerFacing(degrees: 0), [], Tick);

        Assert.Null(_mind.Noticed);
    }

    [Fact]
    public void A_Raider_standing_still_in_Darkness_is_noticed_only_after_firing_a_Shot()
    {
        var raider = RaiderAt(tilesAway: 12);
        var stalker = After(seconds: 10, StalkerFacing(degrees: 0), raider);
        Assert.Null(_mind.Noticed);

        _mind.Sense(ShotFiredBy(raider));
        After(seconds: 4, stalker, raider);

        Assert.Same(raider, _mind.Noticed);
    }

    [Fact]
    public void It_goes_to_where_it_Sensed_a_noise_last()
    {
        _mind.Sense(ShotFiredBy(RaiderAt(tilesAway: -12)));
        var stalker = After(seconds: 0.5f, StalkerFacing(degrees: 0));

        _mind.Sense(ShotFiredBy(RaiderAt(tilesAway: 12)));

        Assert.Contains(SpotsWithin(seconds: 4, stalker), spot => spot.DistanceTo(RaiderAt(tilesAway: 12).Centre) < RaiderWidth);
    }

    [Fact]
    public void Finding_no_one_where_the_noise_was_it_goes_back_to_wander()
    {
        _mind.Sense(ShotFiredBy(RaiderAt(tilesAway: 12)));

        var stalker = After(seconds: 15, StalkerFacing(degrees: 0));

        Assert.Null(_mind.Sighting);
        Assert.InRange(stalker.Centre.Length(), 0, Tiles.ToPixels(DarkSpots.WithinInTiles));
    }

    [Fact]
    public void A_Raider_who_hides_in_Darkness_makes_it_Search_where_it_saw_them_last_and_then_go_back()
    {
        var lastSeenAt = LoseTrackOfRaiderAt(tilesAway: 15);
        var spots = SpotsWithin(seconds: 3, StalkerFacing(degrees: 0));
        Assert.Contains(spots, spot => spot.DistanceTo(lastSeenAt) < RaiderWidth);

        var searched = SpotsWithin(seconds: 6, StalkerAt(spots[^1]));
        Assert.Equal(lastSeenAt, _mind.Sighting);
        Assert.All(searched, spot => Assert.InRange(spot.DistanceTo(lastSeenAt), 0, Tiles.ToPixels(5)));
        AssertGoesAllTheWayRound(lastSeenAt, searched);

        var stalker = After(seconds: 7, StalkerAt(searched[^1]));
        Assert.Null(_mind.Sighting);
        Assert.InRange(stalker.Centre.Length(), 0, Tiles.ToPixels(DarkSpots.WithinInTiles));
    }

    [Fact]
    public void It_Searches_for_about_8_seconds_once_it_is_there()
    {
        _mind.Sense(ShotFiredBy(RaiderAt(tilesAway: 0)));

        var stalker = After(seconds: 7.5f, StalkerFacing(degrees: 0));
        Assert.NotNull(_mind.Sighting);

        After(seconds: 1, stalker);
        Assert.Null(_mind.Sighting);
    }

    [Fact]
    public void A_Shot_while_it_Searches_moves_the_Sighting_and_makes_it_Search_there_as_long()
    {
        LoseTrackOfRaiderAt(tilesAway: 5);
        var stalker = After(seconds: 7, StalkerFacing(degrees: 0));

        var shooter = RaiderAt(tilesAway: -5);
        _mind.Sense(ShotFiredBy(shooter));
        Assert.Equal(shooter.Centre, _mind.Sighting);

        stalker = After(seconds: 7, stalker);
        Assert.Equal(shooter.Centre, _mind.Sighting);
        Assert.InRange(stalker.Centre.DistanceTo(shooter.Centre), 0, Tiles.ToPixels(5));
    }

    [Fact]
    public void A_glimpse_of_someone_while_it_Searches_replaces_the_Sighting()
    {
        LoseTrackOfRaiderAt(tilesAway: 5);
        var stalker = After(seconds: 2, StalkerFacing(degrees: 0));
        var glimpsed = new TestCharacter { Centre = stalker.Centre + Vector2.FromAngle(stalker.Aim) * Tiles.ToPixels(8) };
        var flash = new TestLight { Centre = glimpsed.Centre, ReachInTiles = 1 };
        _surroundings.Add(flash);
        stalker = After(Tick, stalker, glimpsed);
        Assert.Same(glimpsed, _mind.Noticed);

        _surroundings.Remove(flash);
        After(Tick, stalker, glimpsed);

        Assert.Null(_mind.Noticed);
        Assert.Equal(glimpsed.Centre, _mind.Sighting);
    }

    [Fact]
    public void A_Raider_hiding_close_to_the_Sighting_is_found()
    {
        var lastSeenAt = LoseTrackOfRaiderAt(tilesAway: 12);
        var hidden = new TestCharacter { Centre = lastSeenAt + Vector2.Down * Tiles.ToPixels(3) };

        var stalker = StalkerFacing(degrees: 0);
        var found = Enumerable.Range(0, 600).Any(_ =>
        {
            stalker = After(Tick, stalker, hidden);
            return _mind.Noticed is not null;
        });

        Assert.True(found);
    }

    [Fact]
    public void It_crosses_Light_to_Search_but_Searches_in_Darkness()
    {
        var light = new TestLight { Centre = RaiderAt(tilesAway: 6).Centre, ReachInTiles = 3 };
        _surroundings.Add(light);
        _mind.Sense(ShotFiredBy(RaiderAt(tilesAway: 12)));
        var stalker = After(seconds: 2.5f, StalkerFacing(degrees: 0));

        var searched = SpotsWithin(seconds: 7, stalker);

        Assert.All(searched, spot => Assert.True(spot.DistanceTo(light.Centre) > Tiles.ToPixels(light.ReachInTiles)));
    }

    [Fact]
    public void Held_up_on_its_way_to_a_Sighting_it_Searches_where_it_got_to()
    {
        var wall = Tiles.ToPixels(6);
        _surroundings.AddWallAt(wall);
        _mind.Sense(ShotFiredBy(RaiderAt(tilesAway: 12)));

        var stalker = StalkerFacing(degrees: 0);
        List<Vector2> spots = [];
        for (var tick = 0; tick < 6 / Tick; tick++)
        {
            stalker = After(Tick, stalker);
            stalker = stalker with { Centre = stalker.Centre with { X = Mathf.Min(stalker.Centre.X, wall - 14) } };
            spots.Add(stalker.Centre);
        }

        Assert.NotNull(_mind.Sighting);
        var searched = spots[^120..];
        Assert.True(searched.Max(spot => spot.X) - searched.Min(spot => spot.X) > Tiles.ToPixels(1));
        Assert.True(searched.Max(spot => spot.Y) - searched.Min(spot => spot.Y) > Tiles.ToPixels(1));
    }

    [Fact]
    public void Held_up_all_the_while_it_gives_up_in_the_end()
    {
        _mind.Sense(ShotFiredBy(RaiderAt(tilesAway: 12)));

        for (var tick = 0; tick < 9 / Tick; tick++)
        {
            _mind.Decide(StalkerFacing(degrees: 0), [], Tick);
        }

        Assert.Null(_mind.Sighting);
    }

    [Fact]
    public void It_Searches_slightly_slower_than_a_Raider_walks()
    {
        _mind.Sense(ShotFiredBy(RaiderAt(tilesAway: 15)));

        Assert.InRange(SpeedComparedToRaider(SpotsWithin(seconds: 6, StalkerFacing(degrees: 0))), 0.7f, 0.95f);
    }

    [Fact]
    public void A_Shot_does_not_draw_it_away_from_the_Raider_it_noticed()
    {
        var noticed = _surroundings.AddLitRaider(x: 10);
        var stalker = After(Tick, StalkerFacing(degrees: 0), noticed);

        _mind.Sense(ShotFiredBy(RaiderAt(tilesAway: -12)));
        stalker = After(seconds: 1, stalker, noticed);

        Assert.Same(noticed, _mind.Noticed);
        Assert.True(stalker.Centre.X > 0);
    }

    [Fact]
    public void A_shooter_it_sees_only_by_the_Light_of_their_Shot_still_draws_it_to_that_spot()
    {
        var shooter = RaiderAt(tilesAway: 12);
        var flash = new TestLight { Centre = shooter.Centre, ReachInTiles = 1 };
        _surroundings.Add(flash);
        _mind.Sense(ShotFiredBy(shooter));
        var stalker = After(seconds: 0.3f, StalkerFacing(degrees: 0), shooter);
        Assert.Same(shooter, _mind.Noticed);

        _surroundings.Remove(flash);
        After(seconds: 4, stalker, shooter);

        Assert.Same(shooter, _mind.Noticed);
    }

    [Fact]
    public void It_turns_to_the_Raider_it_noticed()
    {
        var raider = _surroundings.AddLitRaider(x: 10);
        var rightAbove = raider.Centre + Vector2.Up * Tiles.ToPixels(10);

        var stalker = After(seconds: 1, StalkerFacing(degrees: 140) with { Centre = rightAbove }, raider);

        Assert.Equal(90, Mathf.RadToDeg(stalker.Aim), tolerance: 0.5f);
    }

    [Fact]
    public void A_Raider_in_Light_is_circled_just_outside_it()
    {
        var raider = RaiderAt(tilesAway: 15);
        var light = new TestLight { Centre = raider.Centre, ReachInTiles = 5, HurtRadiusInTiles = 2 };
        _surroundings.Add(light);
        var stalker = After(seconds: 5, StalkerFacing(degrees: 0), raider);

        var spots = SpotsWithin(seconds: 20, stalker, raider);

        Assert.All(spots, spot => Assert.InRange(spot.DistanceTo(light.Centre), Tiles.ToPixels(5), Tiles.ToPixels(6)));
        AssertGoesAllTheWayRound(raider.Centre, spots);
        Assert.Same(raider, _mind.Noticed);
    }

    [Theory]
    [InlineData(6, 0)]
    [InlineData(11, 0)]
    [InlineData(8, 6)]
    public void A_Raider_on_the_far_side_of_a_large_Light_is_circled_all_the_way_round_it(float x, float y)
    {
        var raider = new TestCharacter { Centre = new Vector2(Tiles.ToPixels(x), Tiles.ToPixels(y)) };
        _surroundings.Add(new TestLight { ReachInTiles = 12 });

        var spots = SpotsWithin(seconds: 25, StalkerAt(RaiderAt(tilesAway: -13).Centre), raider);

        Assert.All(spots, spot => Assert.InRange(spot.Length(), Tiles.ToPixels(12), Tiles.ToPixels(14)));
        AssertGoesAllTheWayRound(Vector2.Zero, spots);
        Assert.Same(raider, _mind.Noticed);
    }

    /// <summary>One picked layout misses the ones in which it freezes.</summary>
    [Fact]
    public void It_keeps_circling_wherever_its_Raider_stands_in_the_Light()
    {
        var frozen =
            from reach in new[] { 4, 6, 8, 12, 16, 20 }
            from raiderAt in new[] { 0.1f, 0.3f, 0.5f, 0.7f, 0.9f, 0.98f }
            from outside in new[] { 0.6f, 2, 4, 6 }
            where !new StalkerMindTests().KeepsCircling(reach, reach * raiderAt, reach + outside)
            select $"Light with reach {reach}, Raider {reach * raiderAt} from its centre, Stalker {outside} outside";

        Assert.Empty(frozen);
    }

    [Fact]
    public void A_thin_Shadow_across_the_Light_does_not_lure_it_in()
    {
        var raider = RaiderAt(tilesAway: 15);
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 6, Spread = new Spread(0, 340) });
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 1 });

        var spots = SpotsWithin(seconds: 25, StalkerFacing(degrees: 0), raider);

        Assert.All(spots, spot => Assert.True(spot.DistanceTo(raider.Centre) > Tiles.ToPixels(5.5f)));
        AssertGoesAllTheWayRound(raider.Centre, spots);
    }

    [Fact]
    public void A_Raider_in_Darkness_is_circled_at_a_few_Raider_widths_without_losing_track_of_them()
    {
        var raider = RaiderAt(tilesAway: 2);
        var spots = new List<Vector2>();
        var stalker = StalkerFacing(degrees: 0);

        for (var tick = 0; tick < 600; tick++)
        {
            stalker = After(Tick, stalker, raider);
            spots.Add(stalker.Centre);
            Assert.Same(raider, _mind.Noticed);
        }

        Assert.All(spots, spot => Assert.InRange(spot.DistanceTo(raider.Centre) / RaiderWidth, 2, 3));
        AssertGoesAllTheWayRound(raider.Centre, spots);
    }

    [Fact]
    public void Light_beside_a_Raider_in_Darkness_makes_it_turn_back()
    {
        var raider = RaiderAt(tilesAway: 2);
        _surroundings.Add(new TestLight { Centre = RaiderAt(tilesAway: 5).Centre, ReachInTiles = 2.5f });

        var spots = SpotsWithin(seconds: 20, StalkerFacing(degrees: 0), raider);

        Assert.Same(raider, _mind.Noticed);
        Assert.All(spots, spot => Assert.True(spot.DistanceTo(RaiderAt(tilesAway: 5).Centre) > Tiles.ToPixels(2.5f)));
        Assert.Contains(spots, spot => spot.Y > Tiles.ToPixels(1));
        Assert.Contains(spots, spot => spot.Y < Tiles.ToPixels(-1));
    }

    [Fact]
    public void A_wall_in_its_way_round_makes_it_turn_back()
    {
        var raider = RaiderAt(tilesAway: 10);
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 5 });
        var wall = Tiles.ToPixels(12);
        _surroundings.AddWallAt(wall);
        var stalker = After(seconds: 3, StalkerFacing(degrees: 0), raider);

        var spots = SpotsWithin(seconds: 30, stalker, raider);

        Assert.Same(raider, _mind.Noticed);
        Assert.All(spots, spot => Assert.True(spot.X < wall));
        Assert.Contains(spots, spot => spot.Y > Tiles.ToPixels(4));
        Assert.Contains(spots, spot => spot.Y < Tiles.ToPixels(-4));
    }

    [Fact]
    public void Held_up_on_its_way_round_it_turns_back()
    {
        var stalker = StalkerFacing(degrees: 0);

        var sides = Enumerable.Range(0, 60)
            .Select(_ => Mathf.Sign(_mind.Decide(stalker, [RaiderAt(StalkerCircle.ClosestInTiles)], Tick).Velocity.Y))
            .Distinct();

        Assert.Equal(2, sides.Count());
    }

    [Fact]
    public void In_Light_with_a_wall_behind_it_it_finds_another_way_into_the_dark()
    {
        var raider = RaiderAt(tilesAway: 10);
        _surroundings.Add(new TestLight { Centre = raider.Centre, ReachInTiles = 11.5f });
        _surroundings.AddWallAt(Tiles.ToPixels(-1));

        var spots = SpotsWithin(seconds: 3, StalkerFacing(degrees: 0), raider);

        Assert.All(spots, spot => Assert.True(spot.X > Tiles.ToPixels(-1)));
        Assert.True(spots[^1].DistanceTo(raider.Centre) > Tiles.ToPixels(11.5f));
    }

    [Fact]
    public void Where_everything_is_lit_it_circles_just_outside_the_Hurt_Radius()
    {
        var raider = RaiderAt(tilesAway: 10);
        _surroundings.Add(new TestLight
        {
            Centre = raider.Centre,
            ReachInTiles = 50,
            HurtRadiusInTiles = 3,
            HurtPerSecondAtCentre = 1,
        });
        var stalker = After(seconds: 3, StalkerFacing(degrees: 0), raider);

        var spots = SpotsWithin(seconds: 20, stalker, raider);

        Assert.All(spots, spot => Assert.InRange(spot.DistanceTo(raider.Centre), Tiles.ToPixels(3), Tiles.ToPixels(4)));
        AssertGoesAllTheWayRound(raider.Centre, spots);
    }

    [Fact]
    public void It_circles_slightly_slower_than_a_Raider_walks()
    {
        var raider = RaiderAt(tilesAway: 2);

        var spots = SpotsWithin(seconds: 5, StalkerFacing(degrees: 0), raider);

        Assert.InRange(SpeedComparedToRaider(spots), 0.7f, 0.95f);
    }

    [Fact]
    public void It_chases_a_Raider_far_away_slightly_faster_than_they_walk()
    {
        var spots = SpotsWithin(seconds: 5, StalkerFacing(degrees: 0), _surroundings.AddLitRaider(x: 60));

        Assert.InRange(SpeedComparedToRaider(spots), 1.05f, 1.3f);
    }

    [Fact]
    public void It_chases_a_Raider_far_away_until_it_circles_them()
    {
        var raider = _surroundings.AddLitRaider(x: 20);

        var stalker = After(seconds: 1, StalkerFacing(degrees: 0), raider);
        Assert.NotEqual(StalkerActivity.Circling, _mind.Activity);

        After(seconds: 3, stalker, raider);
        Assert.Equal(StalkerActivity.Circling, _mind.Activity);
    }

    [Fact]
    public void Losing_track_of_its_Raider_it_no_longer_circles()
    {
        var stalker = After(seconds: 1, StalkerFacing(degrees: 0), RaiderAt(tilesAway: 2));
        Assert.Equal(StalkerActivity.Circling, _mind.Activity);

        After(Tick, stalker);

        Assert.NotEqual(StalkerActivity.Circling, _mind.Activity);
    }

    [Fact]
    public void Following_a_Raider_who_walks_through_Darkness_it_does_not_switch_back_and_forth_between_chasing_and_circling()
    {
        var raider = RaiderAt(tilesAway: 2);
        var step = Vector2.Right * Tiles.ToPixels(Raider.TilesPerSecond) * Tick;
        var stalker = After(seconds: 1, StalkerFacing(degrees: 0), raider);
        List<bool> circling = [];

        for (var tick = 0; tick < 600; tick++)
        {
            raider = raider with { Centre = raider.Centre + step };
            stalker = After(Tick, stalker, raider);
            circling.Add(_mind.Activity is StalkerActivity.Circling);
        }

        Assert.InRange(circling.Zip(circling.Skip(1)).Count(next => next.First != next.Second), 0, 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(180)]
    public void A_Raider_walking_through_Darkness_does_not_shake_it_off(float directionInDegrees)
    {
        var raider = RaiderAt(tilesAway: 2);
        var step = Vector2.FromAngle(Mathf.DegToRad(directionInDegrees)) * Tiles.ToPixels(Raider.TilesPerSecond) * Tick;
        var stalker = After(seconds: 1, StalkerFacing(degrees: 0), raider);

        for (var tick = 0; tick < 600; tick++)
        {
            raider = raider with { Centre = raider.Centre + step };
            stalker = After(Tick, stalker, raider);
            Assert.NotNull(_mind.Noticed);
        }
    }

    [Fact]
    public void Knowing_of_no_Raider_it_wanders_around_its_starting_spot()
    {
        var spots = SpotsWithin(seconds: 120, StalkerFacing(degrees: 0));

        Assert.All(spots, spot => Assert.InRange(spot.Length(), 0, Tiles.ToPixels(DarkSpots.WithinInTiles)));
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

        Assert.InRange(stalker.Centre.Length(), 0, Tiles.ToPixels(DarkSpots.WithinInTiles));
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

    private static void AssertGoesAllTheWayRound(Vector2 centre, List<Vector2> spots)
    {
        var quarters = spots.Select(spot => (spot - centre).Sign()).Where(sign => sign.X * sign.Y != 0);
        Assert.Equal(4, quarters.Distinct().Count());
    }

    private static float SpeedComparedToRaider(List<Vector2> spots)
    {
        var walked = spots.Zip(spots.Skip(1), (from, to) => from.DistanceTo(to)).Sum();
        return walked / ((spots.Count - 1) * Tick) / Tiles.ToPixels(Raider.TilesPerSecond);
    }

    private List<Vector2> SpotsWithin(float seconds, TestCharacter stalker, params ICharacter[] raiders) =>
        [.. _mind.Walk(stalker, seconds, raiders).Select(walked => walked.Centre)];

    /// <summary>Does what it decides for this long, with nothing to hold it up.</summary>
    /// <summary>With the Stalker starting on the other side of the Light than its Raider.</summary>
    private bool KeepsCircling(float reach, float raiderTilesAway, float stalkerTilesAway)
    {
        _surroundings.Add(new TestLight { ReachInTiles = reach });
        var stalker = StalkerAt(RaiderAt(-stalkerTilesAway).Centre);

        var spots = SpotsWithin(seconds: 40, stalker, RaiderAt(raiderTilesAway));

        var afterApproaching = spots.Skip(spots.Count / 4);
        var atTheEnd = spots.TakeLast(Mathf.RoundToInt(2 / Tick)).ToList();
        var walked = atTheEnd.Zip(atTheEnd.Skip(1), (from, to) => from.DistanceTo(to)).Sum();
        return walked > Tiles.ToPixels(1) && afterApproaching.All(spot => spot.Length() < Tiles.ToPixels(reach + 2));
    }

    private TestCharacter After(float seconds, TestCharacter stalker, params ICharacter[] raiders) =>
        _mind.Walk(stalker, seconds, raiders).LastOrDefault(stalker);

    /// <summary>It sees them for a moment before their Light goes out; returns where that was.</summary>
    private Vector2 LoseTrackOfRaiderAt(float tilesAway)
    {
        var raider = RaiderAt(tilesAway);
        var light = new TestLight { Centre = raider.Centre, ReachInTiles = 1 };
        _surroundings.Add(light);
        After(Tick, StalkerFacing(degrees: 0), raider);
        Assert.Same(raider, _mind.Noticed);
        _surroundings.Remove(light);
        return raider.Centre;
    }

    private static TestCharacter StalkerAt(Vector2 centre) => StalkerFacing(degrees: 0) with { Centre = centre };

    private static TestCharacter StalkerFacing(float degrees) => TestCharacter.Stalker() with { Aim = Mathf.DegToRad(degrees) };

    private static TestCharacter RaiderAt(float tilesAway) => new() { Centre = new Vector2(Tiles.ToPixels(tilesAway), 0) };

    private static NoiseMade ShotFiredBy(ICharacter raider) => new(raider.Centre, LoudnessInTiles: 50);
}
