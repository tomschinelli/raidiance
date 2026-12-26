using Godot;
using Raidiance.Enemies;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Tests;

/// <summary>What a Stalker does in a Room without any Darkness or Shadow to go to.</summary>
public class StalkerInFloodedRoomTests
{
    // Between the centres; their bodies are a little less than one tile wide.
    private const float RightBesideInTiles = 1.1f;

    private static readonly TestStalkerNumbers Numbers = new() { StaggerSeconds = 0.6f };

    private readonly TestSurroundings _surroundings = new();
    private readonly LevelOverseer _levelOverseer;
    private readonly StalkerMind _mind;

    public StalkerInFloodedRoomTests()
    {
        _levelOverseer = new LevelOverseer(_surroundings);
        _mind = new StalkerMind(_levelOverseer, new Paths(_surroundings), startingSpot: Vector2.Zero, new Random(Seed: 1), new StalkerStrikeTurns(), Numbers, strikes: false);
        _surroundings.AddBox(x: -11, y: -7, width: 22, height: 1);
        _surroundings.AddBox(x: -11, y: 6, width: 22, height: 1);
        _surroundings.AddBox(x: -11, y: -6, width: 1, height: 12);
        _surroundings.AddBox(x: 10, y: -6, width: 1, height: 12);
        _surroundings.Add(new TestLight { ReachInTiles = 50 });
    }

    [Fact]
    public void It_goes_straight_for_the_Raider_and_stays_on_them()
    {
        var raider = RaiderAt(6, 3);

        var walked = _mind.Walk(StalkerAt(-6, 0), 4, [raider]);

        Assert.True(TilesBetween(walked[90], raider) < RightBesideInTiles);
        Assert.All(walked[90..], stalker => Assert.True(TilesBetween(stalker, raider) < RightBesideInTiles));
        Assert.NotEqual(StalkerActivity.Circling, _mind.Activity);
    }

    [Fact]
    public void After_a_stagger_too()
    {
        var raider = RaiderAt(6, 3);
        _mind.Stagger(StalkerAt(-6, 0), raider);

        var walked = _mind.Walk(StalkerAt(-6, 0), Numbers.StaggerSeconds + 2, [raider]);

        Assert.True(TilesBetween(walked[^1], raider) < RightBesideInTiles);
    }

    [Fact]
    public void A_Hurt_Radius_and_something_low_in_its_way_make_it_walk_around()
    {
        var raider = RaiderAt(7, 0);
        _surroundings.Add(HurtingLight(0, 0, hurtRadius: 2));
        _surroundings.AddLowBox(x: 3, y: -4, width: 1, height: 8);

        var walked = _mind.Walk(StalkerAt(-6, 0), 6, [raider]);

        Assert.All(walked, stalker => Assert.Equal(0, _levelOverseer.HurtAt(stalker.Centre)));
        Assert.True(TilesBetween(walked[^1], raider) < RightBesideInTiles);
    }

    [Fact]
    public void A_sliver_of_Shadow_on_its_way_does_not_stop_it()
    {
        var surroundings = new TestSurroundings();
        // All round, but for a sliver above its middle.
        surroundings.Add(new TestLight { ReachInTiles = 60, Spread = new Spread(Mathf.Pi / 2, 356) });
        var mind = new StalkerMind(new LevelOverseer(surroundings), new Paths(surroundings), Vector2.Zero, new Random(Seed: 1), new StalkerStrikeTurns(), Numbers, strikes: false);
        var raider = RaiderAt(6, -8);

        var walked = mind.Walk(StalkerAt(-6, -8), 4, [raider]);

        Assert.True(TilesBetween(walked[^1], raider) < RightBesideInTiles);
    }

    [Fact]
    public void Where_everything_hurts_it_still_goes_for_the_Raider()
    {
        var raider = RaiderAt(6, 3);
        _surroundings.Add(HurtingLight(0, 0, hurtRadius: 40));

        var walked = _mind.Walk(StalkerAt(-6, 0), 4, [raider]);

        Assert.True(TilesBetween(walked[^1], raider) < RightBesideInTiles);
    }

    [Fact]
    public void Knowing_of_no_Raider_it_goes_to_the_least_harmful_spot_and_stays_there()
    {
        _surroundings.Add(HurtingLight(-9, 0, hurtRadius: 40));

        var walked = _mind.Walk(StalkerAt(-6, 0), 6, []);

        var end = walked[^1].Centre;
        Assert.True(end.X > Tiles.ToPixels(9));
        Assert.All(walked[^120..], stalker => Assert.Equal(end, stalker.Centre));
    }

    [Fact]
    public void Knowing_of_no_Raider_it_leaves_a_Hurt_Radius_and_stays_out_of_it()
    {
        _surroundings.Add(HurtingLight(-7, 0, hurtRadius: 4));

        var walked = _mind.Walk(StalkerAt(-6, 0), 6, []);

        Assert.All(walked[90..], stalker => Assert.Equal(0, _levelOverseer.HurtAt(stalker.Centre)));
    }

    /// <summary>One picked layout misses the ones in which it gets stuck.</summary>
    [Fact]
    public void It_gets_to_the_Raider_wherever_they_and_what_is_in_its_way_are()
    {
        var stuck =
            from boxAt in new[] { -4f, -1.5f, 2.3f }
            from raiderX in new[] { -7f, 0.4f, 4.7f, 9.5f }
            from raiderY in new[] { -5.5f, -2.2f, 0, 5.5f }
            from hurtAt in new[] { -3f, 4 }
            where !new StalkerInFloodedRoomTests().GetsTo(RaiderAt(raiderX, raiderY), boxAt, hurtAt)
            select $"Raider at {raiderX}, {raiderY}, box at {boxAt}, Hurt Radius at {hurtAt}";

        Assert.Empty(stuck);
    }

    /// <summary>True too where the Raider is inside the Hurt Radius or stands in the box, which is not what this is about.</summary>
    private bool GetsTo(TestCharacter raider, float boxAt, float hurtAt)
    {
        _surroundings.AddLowBox(x: boxAt, y: -3, width: 1.5f, height: 5);
        _surroundings.Add(HurtingLight(hurtAt, 3, hurtRadius: 1.5f));
        var paths = new Paths(_surroundings);
        paths.Refresh();
        if (_levelOverseer.HurtAt(raider.Centre) > 0 || !paths.HasRoom(raider.Centre))
        {
            return true;
        }

        var stalker = StalkerAt(-9, 0);
        var walked = _mind.Walk(stalker with { Aim = stalker.Centre.AngleToPoint(raider.Centre) }, 6, [raider]);
        return walked[^60..].All(after => TilesBetween(after, raider) < RightBesideInTiles
            && _levelOverseer.HurtAt(after.Centre) == 0);
    }

    private static TestCharacter StalkerAt(float x, float y) => TestCharacter.Stalker() with { Centre = At(x, y) };

    private static TestCharacter RaiderAt(float x, float y) => new() { Centre = At(x, y) };

    private static TestLight HurtingLight(float x, float y, float hurtRadius) => new()
    {
        Centre = At(x, y),
        ReachInTiles = 50,
        HurtRadiusInTiles = hurtRadius,
        HurtPerSecondAtCentre = 1,
    };

    private static Vector2 At(float x, float y) => new(Tiles.ToPixels(x), Tiles.ToPixels(y));

    private static float TilesBetween(TestCharacter one, TestCharacter other) =>
        one.Centre.DistanceTo(other.Centre) / Tiles.PixelsPerTile;
}
