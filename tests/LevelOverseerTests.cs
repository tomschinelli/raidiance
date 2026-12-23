using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class LevelOverseerTests
{
    private static readonly Vector2 Spot = new(320, 0);

    private readonly TestSurroundings _surroundings = new();
    private readonly LevelOverseer _levelOverseer;

    public LevelOverseerTests() => _levelOverseer = new LevelOverseer(_surroundings);

    [Fact]
    public void Without_a_Light_Source_no_one_is_exposed()
    {
        Assert.False(_levelOverseer.IsExposed(Spot));
    }

    [Theory]
    [InlineData(11, true)]
    [InlineData(9, false)]
    public void Light_exposes_as_far_as_it_reaches(float reachInTiles, bool exposed)
    {
        _surroundings.Add(new TestLight { ReachInTiles = reachInTiles });

        Assert.Equal(exposed, _levelOverseer.IsExposed(Spot));
    }

    [Fact]
    public void No_one_is_exposed_in_Shadow()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 20 });
        _surroundings.AddStandingLightSourceAt(x: 160);

        Assert.False(_levelOverseer.IsExposed(Spot));
    }

    [Fact]
    public void Shadow_from_one_Light_Source_does_not_keep_out_another()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 20 });
        _surroundings.AddWallAt(x: 160);
        _surroundings.Add(new TestLight { Centre = new Vector2(480, 0), ReachInTiles = 20 });

        Assert.True(_levelOverseer.IsExposed(Spot));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(29, true)]
    [InlineData(-29, true)]
    [InlineData(31, false)]
    [InlineData(180, false)]
    public void A_cone_exposes_only_in_front_of_it(float facingInDegrees, bool exposed)
    {
        _surroundings.Add(new TestLight
        {
            ReachInTiles = 20,
            Spread = new Spread(Mathf.DegToRad(facingInDegrees), WidthInDegrees: 60),
        });

        Assert.Equal(exposed, _levelOverseer.IsExposed(Spot));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(44, true)]
    [InlineData(-44, true)]
    [InlineData(46, false)]
    [InlineData(-46, false)]
    [InlineData(180, false)]
    [InlineData(360 + 44, true)]
    [InlineData(-360 - 46, false)]
    public void Line_of_Sight_reaches_only_in_front(float aimInDegrees, bool inSight)
    {
        var viewer = new TestCharacter { Aim = Mathf.DegToRad(aimInDegrees), FieldOfViewInDegrees = 90 };

        Assert.Equal(inSight, _levelOverseer.IsInLineOfSight(viewer, Spot));
    }

    [Theory]
    [InlineData(120, true)]
    [InlineData(90, false)]
    public void Each_viewer_has_their_own_width_of_view(float fieldOfViewInDegrees, bool inSight)
    {
        var viewer = new TestCharacter
        {
            Aim = Mathf.DegToRad(50),
            FieldOfViewInDegrees = fieldOfViewInDegrees,
        };

        Assert.Equal(inSight, _levelOverseer.IsInLineOfSight(viewer, Spot));
    }

    [Fact]
    public void A_viewer_who_sees_all_round_has_nothing_behind_them()
    {
        var directions = Enumerable.Range(0, 360).Select(degrees => Mathf.DegToRad((float)degrees));

        Assert.All(directions, direction => Assert.True(_levelOverseer.IsInLineOfSight(
            new TestCharacter { Aim = direction + Mathf.Pi, FieldOfViewInDegrees = 360 },
            Vector2.FromAngle(direction) * 100)));
    }

    [Fact]
    public void Walls_block_Line_of_Sight()
    {
        _surroundings.AddWallAt(x: 160);

        Assert.False(_levelOverseer.IsInLineOfSight(new TestCharacter(), Spot));
    }

    [Fact]
    public void A_standing_Light_Source_does_not_block_Line_of_Sight()
    {
        _surroundings.AddStandingLightSourceAt(x: 160);

        Assert.True(_levelOverseer.IsInLineOfSight(new TestCharacter(), Spot));
    }

    [Fact]
    public void Someone_lit_and_in_Line_of_Sight_is_seen_by_a_viewer_in_Darkness()
    {
        _surroundings.Add(new TestLight { Centre = Spot, ReachInTiles = 2 });

        Assert.True(_levelOverseer.Sees(new TestCharacter(), new TestCharacter { Centre = Spot }));
    }

    [Fact]
    public void Someone_in_Darkness_is_not_seen_by_a_viewer_in_Light()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 2 });

        Assert.False(_levelOverseer.Sees(new TestCharacter(), new TestCharacter { Centre = Spot }));
    }

    [Fact]
    public void Someone_lit_behind_the_viewer_is_not_seen()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 20 });

        Assert.False(_levelOverseer.Sees(new TestCharacter { Aim = Mathf.Pi }, new TestCharacter { Centre = Spot }));
    }

    [Fact]
    public void Someone_lit_behind_a_wall_is_not_seen()
    {
        _surroundings.AddWallAt(x: 160);
        _surroundings.Add(new TestLight { Centre = Spot, ReachInTiles = 2 });

        Assert.False(_levelOverseer.Sees(new TestCharacter(), new TestCharacter { Centre = Spot }));
    }

    [Theory]
    [InlineData(0, 8)]
    [InlineData(1, 6)]
    [InlineData(3, 2)]
    [InlineData(4, 0)]
    [InlineData(5, 0)]
    public void Light_hurts_more_the_closer_one_gets_inside_the_Hurt_Radius(float tilesAway, float hurt)
    {
        _surroundings.Add(new TestLight { ReachInTiles = 10, HurtRadiusInTiles = 4, HurtPerSecondAtCentre = 8 });

        Assert.Equal(hurt, _levelOverseer.HurtAt(new Vector2(Tiles.ToPixels(tilesAway), 0)), tolerance: 0.001f);
    }

    [Fact]
    public void Light_without_a_Hurt_Radius_hurts_no_one_even_at_its_centre()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 10, HurtRadiusInTiles = 0, HurtPerSecondAtCentre = 8 });

        Assert.Equal(0, _levelOverseer.HurtAt(Vector2.Zero));
    }

    [Fact]
    public void Light_does_not_hurt_in_Shadow_inside_its_Hurt_Radius()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 20, HurtRadiusInTiles = 15, HurtPerSecondAtCentre = 8 });
        _surroundings.AddStandingLightSourceAt(x: 160);

        Assert.Equal(0, _levelOverseer.HurtAt(Spot));
    }

    [Fact]
    public void Light_Sources_hurt_together_where_their_Hurt_Radii_overlap()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 10, HurtRadiusInTiles = 4, HurtPerSecondAtCentre = 8 });
        _surroundings.Add(new TestLight { ReachInTiles = 10, HurtRadiusInTiles = 2, HurtPerSecondAtCentre = 3 });

        Assert.Equal(11, _levelOverseer.HurtAt(Vector2.Zero));
    }

    [Theory]
    [InlineData(0, 6)]
    [InlineData(90, 0)]
    public void A_cone_hurts_only_where_it_shines(float facingInDegrees, float hurt)
    {
        _surroundings.Add(new TestLight
        {
            ReachInTiles = 10,
            HurtRadiusInTiles = 4,
            HurtPerSecondAtCentre = 8,
            Spread = new Spread(Mathf.DegToRad(facingInDegrees), WidthInDegrees: 60),
        });

        Assert.Equal(hurt, _levelOverseer.HurtAt(new Vector2(Tiles.ToPixels(1), 0)), tolerance: 0.001f);
    }

    [Theory]
    [InlineData(true, 8)]
    [InlineData(false, 0)]
    public void Light_hurts_only_the_light_averse(bool isLightAverse, float hurt)
    {
        _surroundings.Add(new TestLight { ReachInTiles = 10, HurtRadiusInTiles = 4, HurtPerSecondAtCentre = 8 });

        Assert.Equal(hurt, _levelOverseer.HurtTo(new TestCharacter { IsLightAverse = isLightAverse }));
    }

    [Theory]
    [InlineData(0, 12)]
    [InlineData(1, 6)]
    [InlineData(1.5f, 3)]
    [InlineData(2, 0)]
    [InlineData(3, 0)]
    public void A_burst_hurts_more_the_closer_one_is_to_it(float tilesAway, float hurt)
    {
        var burst = new Burst(Vector2.Zero, HurtRadiusInTiles: 2, HurtAtCentre: 12);

        Assert.Equal(hurt, _levelOverseer.HurtBy(burst, LightAverseAt(tilesAway)), tolerance: 0.001f);
    }

    [Fact]
    public void A_burst_does_not_hurt_behind_a_pillar_right_beside_it()
    {
        _surroundings.AddWallAt(x: 16);
        var burst = new Burst(Vector2.Zero, HurtRadiusInTiles: 2, HurtAtCentre: 12);

        Assert.Equal(0, _levelOverseer.HurtBy(burst, LightAverseAt(tilesAway: 1)));
    }

    [Fact]
    public void A_burst_hurts_whoever_it_hit_directly_in_full_even_though_it_stopped_short_of_their_centre()
    {
        var hit = LightAverseAt(tilesAway: 1);
        var burst = new Burst(Vector2.Zero, HurtRadiusInTiles: 2, HurtAtCentre: 12, DirectHit: hit);

        Assert.Equal(12, _levelOverseer.HurtBy(burst, hit), tolerance: 0.001f);
        Assert.Equal(6, _levelOverseer.HurtBy(burst, LightAverseAt(tilesAway: 1)), tolerance: 0.001f);
    }

    [Fact]
    public void A_burst_that_hit_a_Raider_hurts_no_Raider()
    {
        var raider = new TestCharacter { Centre = new Vector2(Tiles.ToPixels(1), 0) };
        var burst = new Burst(Vector2.Zero, HurtRadiusInTiles: 2, HurtAtCentre: 12, DirectHit: raider);

        Assert.Equal(0, _levelOverseer.HurtBy(burst, raider));
    }

    [Fact]
    public void A_burst_never_hurts_a_Raider()
    {
        var burst = new Burst(Vector2.Zero, HurtRadiusInTiles: 2, HurtAtCentre: 12);

        Assert.Equal(0, _levelOverseer.HurtBy(burst, new TestCharacter()));
    }

    [Theory]
    [InlineData(49, true)]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void A_noise_is_Sensed_as_far_as_it_is_loud(float tilesAway, bool sensed)
    {
        var noise = new NoiseMade(new Vector2(Tiles.ToPixels(tilesAway), 0), LoudnessInTiles: 50);

        Assert.Equal(sensed, _levelOverseer.CanSense(new TestCharacter(), noise));
    }

    [Fact]
    public void Walls_do_not_muffle_a_noise()
    {
        _surroundings.AddWallAt(x: 160);

        Assert.True(_levelOverseer.CanSense(new TestCharacter(), new NoiseMade(Spot, LoudnessInTiles: 50)));
    }

    [Theory]
    [InlineData(1.9f, true)]
    [InlineData(2.1f, false)]
    public void Someone_close_by_is_Sensed_all_round_even_in_Darkness(float tilesAway, bool sensed)
    {
        var listener = new TestCharacter { Aim = Mathf.Pi };
        var other = new TestCharacter { Centre = new Vector2(Tiles.ToPixels(tilesAway), 0) };

        Assert.Equal(sensed, _levelOverseer.SensesNearby(listener, other, withinTiles: 2));
    }

    [Fact]
    public void Walls_keep_someone_close_by_from_being_Sensed()
    {
        _surroundings.AddWallAt(x: 16);
        var other = new TestCharacter { Centre = new Vector2(Tiles.ToPixels(1), 0) };

        Assert.False(_levelOverseer.SensesNearby(new TestCharacter(), other, withinTiles: 2));
    }

    private static TestCharacter LightAverseAt(float tilesAway) =>
        new() { Centre = new Vector2(Tiles.ToPixels(tilesAway), 0), IsLightAverse = true };
}
