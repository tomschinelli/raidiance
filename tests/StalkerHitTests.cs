using Godot;
using Raidiance.Enemies;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class StalkerHitTests
{
    private const float Tick = StalkerWalk.Tick;

    private static readonly TestStalkerNumbers Numbers = new() { StaggerSeconds = 0.6f };

    private readonly TestSurroundings _surroundings = new();
    private readonly StalkerMind _mind;

    public StalkerHitTests() =>
        _mind = new StalkerMind(new LevelOverseer(_surroundings), new Paths(_surroundings), startingSpot: Vector2.Zero, new Random(Seed: 1), new StalkerStrikeTurns(), Numbers, strikes: false);

    [Fact]
    public void A_Stalker_hurt_by_an_attack_stands_staggered_for_a_moment_and_then_goes_on()
    {
        var raider = _surroundings.AddLitRaider(x: 10);
        _mind.Decide(TestCharacter.Stalker(), [raider], Tick);

        _mind.Stagger(TestCharacter.Stalker(), raider);
        var staggered = _mind.Walk(TestCharacter.Stalker(), Numbers.StaggerSeconds - 0.1f, [raider]);
        var after = _mind.Walk(TestCharacter.Stalker(), 0.5f, [raider]);

        Assert.Equal(Vector2.Zero, staggered[^1].Centre);
        Assert.NotEqual(Vector2.Zero, after[^1].Centre);
    }

    [Fact]
    public void Being_staggered_wears_off()
    {
        var raider = _surroundings.AddLitRaider(x: 10);
        _mind.Stagger(TestCharacter.Stalker(), raider);
        Assert.Equal(StalkerActivity.Staggered, _mind.Activity);

        _mind.Decide(TestCharacter.Stalker(), [raider], Numbers.StaggerSeconds + Tick);

        Assert.NotEqual(StalkerActivity.Staggered, _mind.Activity);
    }

    [Fact]
    public void A_Raider_whose_attack_hurts_it_becomes_the_one_it_goes_for()
    {
        var near = _surroundings.AddLitRaider(x: 5);
        var far = _surroundings.AddLitRaider(x: 15, y: 1.25f);
        _mind.Decide(TestCharacter.Stalker(), [near, far], Tick);
        Assert.Same(near, _mind.Noticed);

        _mind.Stagger(TestCharacter.Stalker(), far);
        _mind.Decide(TestCharacter.Stalker(), [near, far], Tick);

        Assert.Same(far, _mind.Noticed);
    }

    [Fact]
    public void It_keeps_the_Raider_who_hit_it_while_a_nearer_one_is_in_view()
    {
        var near = _surroundings.AddLitRaider(x: 5);
        var far = _surroundings.AddLitRaider(x: 15, y: 1.25f);
        _mind.Stagger(TestCharacter.Stalker(), far);

        _mind.Walk(TestCharacter.Stalker(), 2, [near, far]);

        Assert.Same(far, _mind.Noticed);
    }

    [Fact]
    public void An_attack_from_the_Darkness_sends_it_to_Search_where_the_Raider_stood()
    {
        var attacker = DarkRaiderAt(tilesAway: 8);

        _mind.Stagger(TestCharacter.Stalker(), attacker);
        _mind.Decide(TestCharacter.Stalker(), [attacker], Tick);

        Assert.Null(_mind.Noticed);
        Assert.Equal(attacker.Centre, _mind.Sighting);
    }

    [Fact]
    public void A_lit_attacker_behind_it_stays_the_one_it_goes_for_with_another_Raider_in_front()
    {
        var attacker = _surroundings.AddLitRaider(x: -12);
        var other = _surroundings.AddLitRaider(x: 6);
        _mind.Decide(TestCharacter.Stalker(), [other, attacker], Tick);
        _mind.Stagger(TestCharacter.Stalker(), attacker);

        var noticed = NoticedWhileWalking(seconds: 5, attacker, other);

        Assert.DoesNotContain(other, noticed);
        Assert.Same(attacker, noticed[^1]);
    }

    [Fact]
    public void It_Searches_where_an_attacker_in_Darkness_stood_before_it_goes_for_another_Raider()
    {
        var attacker = DarkRaiderAt(tilesAway: 12);
        // Further on the same way, so that it has them in view all along.
        var other = _surroundings.AddLitRaider(x: 22);
        _mind.Stagger(TestCharacter.Stalker(), attacker);
        // They walked off since.
        ICharacter[] raiders = [attacker with { Centre = new Vector2(0, Tiles.ToPixels(60)) }, other];

        var stalker = TestCharacter.Stalker();
        while (_mind.Noticed is null && stalker.Centre.X < other.Centre.X)
        {
            Assert.Equal(attacker.Centre, _mind.Sighting);
            stalker = _mind.Walk(stalker, Tick, raiders)[^1];
        }

        Assert.Same(other, _mind.Noticed);
        Assert.True(TilesBetween(stalker, attacker) < 1);
    }

    [Fact]
    public void Seeing_the_attacker_only_by_the_Light_of_their_attack_it_still_goes_for_them()
    {
        var attacker = DarkRaiderAt(tilesAway: 12);
        var other = _surroundings.AddLitRaider(x: 8, y: 1.875f);
        var flash = new TestLight { Centre = attacker.Centre, ReachInTiles = 1, IsBrief = true };
        _surroundings.Add(flash);
        _mind.Stagger(TestCharacter.Stalker(), attacker);
        var staggered = _mind.Walk(TestCharacter.Stalker(), 0.2f, [attacker, other]);
        _surroundings.Remove(flash);

        _mind.Walk(staggered[^1], 1, [attacker, other]);

        Assert.Null(_mind.Noticed);
        Assert.Equal(attacker.Centre, _mind.Sighting);
    }

    [Fact]
    public void Another_Raiders_noise_does_not_draw_it_away_from_the_attacker_but_their_attack_does()
    {
        var attacker = DarkRaiderAt(tilesAway: 12);
        var other = DarkRaiderAt(tilesAway: -15);
        _mind.Stagger(TestCharacter.Stalker(), attacker);

        _mind.Sense(new NoiseMade(other.Centre, LoudnessInTiles: 50));
        _mind.Decide(TestCharacter.Stalker(), [attacker, other], Tick);
        Assert.Equal(attacker.Centre, _mind.Sighting);

        _mind.Stagger(TestCharacter.Stalker(), other);
        _mind.Decide(TestCharacter.Stalker(), [attacker, other], Tick);
        Assert.Equal(other.Centre, _mind.Sighting);
    }

    [Fact]
    public void An_attacker_who_left_the_Raid_is_Searched_for_and_then_forgotten()
    {
        var other = _surroundings.AddLitRaider(x: 22);
        _mind.Stagger(TestCharacter.Stalker(), DarkRaiderAt(tilesAway: 12));

        _mind.Decide(TestCharacter.Stalker(), [other], Tick);
        Assert.Null(_mind.Noticed);
        _mind.Walk(TestCharacter.Stalker(), 8, [other]);

        Assert.Same(other, _mind.Noticed);
    }

    [Fact]
    public void After_a_stagger_it_retreats_from_the_Raider_for_a_couple_of_seconds_and_then_comes_back()
    {
        var raider = _surroundings.AddLitRaider(x: 5);
        _mind.Stagger(TestCharacter.Stalker(), raider);

        var retreat = _mind.Walk(TestCharacter.Stalker(), Numbers.StaggerSeconds + 2, [raider]);
        var after = _mind.Walk(retreat[^1], 3, [raider]);

        Assert.True(TilesBetween(retreat[^1], raider) > 8);
        Assert.True(TilesBetween(after[^1], raider) < 3);
    }

    [Fact]
    public void Attacked_from_the_Darkness_it_retreats_too_before_it_Searches_where_the_Raider_stood()
    {
        var attacker = DarkRaiderAt(tilesAway: 8);
        _mind.Stagger(TestCharacter.Stalker(), attacker);

        var retreat = _mind.Walk(TestCharacter.Stalker(), Numbers.StaggerSeconds + 1.5f, [attacker]);
        var after = _mind.Walk(retreat[^1], 4, [attacker]);

        Assert.True(TilesBetween(retreat[^1], attacker) > 11);
        Assert.Contains(after, stalker => TilesBetween(stalker, attacker) < 3);
    }

    [Fact]
    public void Out_in_the_Light_when_it_is_hit_it_retreats_into_the_dark()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 10 });
        var raider = _surroundings.AddLitRaider(x: 5);
        _mind.Stagger(TestCharacter.Stalker(), raider);

        var retreat = _mind.Walk(TestCharacter.Stalker(), Numbers.StaggerSeconds + 3, [raider]);

        Assert.All(retreat[^60..], stalker => Assert.True(stalker.Centre.Length() > Tiles.ToPixels(10)));
        Assert.Equal(StalkerActivity.Retreating, _mind.Activity);
    }

    [Fact]
    public void Cornered_by_a_wall_it_does_not_get_past_the_Raider_to_retreat()
    {
        _surroundings.AddWallAt(x: -30);
        var raider = _surroundings.AddLitRaider(x: 2);
        _surroundings.AddBox(x: -3, y: -2, width: 30, height: 1);
        _surroundings.AddBox(x: -3, y: 1, width: 30, height: 1);
        _mind.Stagger(TestCharacter.Stalker(), raider);

        var retreat = _mind.Walk(TestCharacter.Stalker(), Numbers.StaggerSeconds + 1.5f, [raider]);

        Assert.All(retreat, stalker => Assert.True(stalker.Centre.X < raider.Centre.X));
    }

    [Fact]
    public void Steady_Light_drives_it_back_into_the_dark_at_once_and_it_comes_back()
    {
        var raider = _surroundings.AddLitRaider(x: 12);
        _mind.Decide(TestCharacter.Stalker(), [raider], Tick);
        _surroundings.Add(new TestLight { Centre = new Vector2(1, 0), ReachInTiles = 5, HurtRadiusInTiles = 3, HurtPerSecondAtCentre = 1 });

        var retreat = _mind.Walk(TestCharacter.Stalker(), 2, [raider]);
        Assert.NotEqual(Vector2.Zero, retreat[0].Centre);
        Assert.Equal(StalkerActivity.Retreating, _mind.Activity);
        Assert.All(retreat[^30..], stalker => Assert.InRange(stalker.Centre.Length() / Tiles.PixelsPerTile, 5, 7));

        var after = _mind.Walk(retreat[^1], 4, [raider]);
        Assert.Contains(after, stalker => TilesBetween(stalker, raider) < 3);
    }

    [Fact]
    public void A_body_in_the_way_of_its_retreat_makes_it_take_another_way_out_of_the_Light()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 5, HurtRadiusInTiles = 3, HurtPerSecondAtCentre = 1 });
        var raider = _surroundings.AddLitRaider(x: 12);
        var stalker = TestCharacter.Stalker() with { Centre = new Vector2(Tiles.ToPixels(-1), 0) };

        var walked = _mind.Walk(stalker, 3, [raider], BlockedByBodyAt(x: -2.5f, y: 0));

        AssertGotOutOfTheLight(walked, hurtRadius: 3, reach: 5);
    }

    [Fact]
    public void A_body_in_the_only_way_into_the_dark_does_not_send_it_back_through_the_Hurt_Radius()
    {
        AddCorridorClosedAt(x: 8);
        _surroundings.Add(new TestLight { ReachInTiles = 7, HurtRadiusInTiles = 3, HurtPerSecondAtCentre = 1 });
        var raider = _surroundings.AddLitRaider(x: 7);
        var stalker = TestCharacter.Stalker() with { Centre = new Vector2(Tiles.ToPixels(-1), 0) };

        var blocked = _mind.Walk(stalker, 4, [raider], BlockedByBodyAt(x: -5, y: 0));
        Assert.Equal(StalkerActivity.Retreating, _mind.Activity);
        Assert.All(blocked, step => Assert.True(step.Centre.X <= stalker.Centre.X));

        var free = _mind.Walk(blocked[^1], 2, [raider]);
        AssertGotOutOfTheLight(free, hurtRadius: 3, reach: 7);
    }

    private static void AssertGotOutOfTheLight(List<TestCharacter> walked, float hurtRadius, float reach)
    {
        float[] tilesOut = [.. walked.Select(stalker => stalker.Centre.Length() / Tiles.PixelsPerTile)];
        Assert.DoesNotContain(tilesOut.SkipWhile(tiles => tiles < hurtRadius), tiles => tiles < hurtRadius);
        Assert.Contains(tilesOut, tiles => tiles > reach);
    }

    /// <summary>Too narrow for two to pass each other in, and open only at the far left.</summary>
    private void AddCorridorClosedAt(float x)
    {
        _surroundings.AddBox(x: -30, y: -1.6f, width: 30 + x, height: 1);
        _surroundings.AddBox(x: -30, y: 0.6f, width: 30 + x, height: 1);
        _surroundings.AddBox(x, y: -2, width: 1, height: 4);
    }

    /// <summary>Something that its paths know nothing of, as a Raider is, slides it off or stops it.</summary>
    private static Func<Vector2, Vector2, Vector2> BlockedByBodyAt(float x, float y)
    {
        const float Touching = 28;
        var body = new Vector2(Tiles.ToPixels(x), Tiles.ToPixels(y));
        return (from, step) =>
        {
            var to = from + step;
            return to.DistanceTo(body) < Touching ? body + body.DirectionTo(to) * Touching : to;
        };
    }

    /// <summary>Whom it has noticed after each tick.</summary>
    private List<ICharacter?> NoticedWhileWalking(float seconds, params ICharacter[] raiders)
    {
        List<ICharacter?> noticed = [];
        var stalker = TestCharacter.Stalker();
        for (var tick = 0; tick < seconds / Tick; tick++)
        {
            stalker = _mind.Walk(stalker, Tick, raiders)[^1];
            noticed.Add(_mind.Noticed);
        }

        return noticed;
    }

    private static float TilesBetween(TestCharacter one, TestCharacter other) =>
        one.Centre.DistanceTo(other.Centre) / Tiles.PixelsPerTile;

    private static TestCharacter DarkRaiderAt(float tilesAway) => new() { Centre = new Vector2(Tiles.ToPixels(tilesAway), 0) };
}
