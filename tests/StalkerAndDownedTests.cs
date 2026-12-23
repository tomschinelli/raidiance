using Godot;
using Raidiance.Enemies;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class StalkerAndDownedTests
{
    private const float Tick = StalkerWalk.Tick;

    private readonly TestSurroundings _surroundings = new();
    private readonly StalkerMind _mind;

    public StalkerAndDownedTests() => _mind = new StalkerMind(
        new LevelOverseer(_surroundings), new Paths(_surroundings), startingSpot: Vector2.Zero, new Random(1), new StrikeTurns());

    [Fact]
    public void It_turns_to_another_Raider_once_its_chosen_one_is_Downed()
    {
        var chosen = LitRaiderAt(tilesAway: 5);
        var other = LitRaiderAt(tilesAway: 8);
        Decide(chosen, other);
        Assert.Same(chosen, _mind.Noticed);

        chosen.IsDowned = true;
        Decide(chosen, other);

        Assert.Same(other, _mind.Noticed);
    }

    [Fact]
    public void It_does_not_notice_a_Downed_Raider()
    {
        var downed = LitRaiderAt(tilesAway: 5);
        downed.IsDowned = true;

        Decide(downed);

        Assert.Null(_mind.Noticed);
    }

    [Fact]
    public void With_no_one_else_around_it_does_not_Search_for_a_Raider_who_is_Downed()
    {
        var chosen = LitRaiderAt(tilesAway: 5);
        Decide(chosen);

        chosen.IsDowned = true;
        Decide(chosen);

        Assert.Null(_mind.Noticed);
        Assert.Null(_mind.Sighting);
    }

    [Fact]
    public void It_does_not_go_for_an_attacker_in_Darkness_who_is_Downed_by_now()
    {
        var attacker = new TestCharacter { Centre = Along(-8) };
        var other = LitRaiderAt(tilesAway: 8);
        _mind.Stagger(attacker);

        attacker.IsDowned = true;
        Decide(attacker, other);

        Assert.Same(other, _mind.Noticed);
    }

    [Fact]
    public void Its_lunge_passes_over_a_Downed_Raider_and_strikes_whoever_is_behind_them()
    {
        var standing = new TestCharacter { Centre = Along(2) };
        var stalker = new TestCharacter { FieldOfViewInDegrees = StalkerMind.FieldOfViewInDegrees, IsLightAverse = true };
        while (!_mind.IsWindingUp)
        {
            stalker = _mind.Walk(stalker, Tick, [standing])[^1];
        }

        var between = new TestCharacter { Centre = stalker.Centre.Lerp(standing.Centre, 0.5f), IsDowned = true };
        List<ICharacter> struck = [];
        while (_mind.IsWindingUp || _mind.IsLunging)
        {
            stalker = _mind.Walk(stalker, Tick, [between, standing])[^1];
            struck.AddRange(_mind.Struck is { } raider ? [raider] : []);
        }

        Assert.Same(standing, Assert.Single(struck));
    }

    private void Decide(params ICharacter[] raiders) => _mind.Decide(
        new TestCharacter { FieldOfViewInDegrees = StalkerMind.FieldOfViewInDegrees, IsLightAverse = true }, raiders, Tick);

    private TestCharacter LitRaiderAt(float tilesAway)
    {
        _surroundings.Add(new TestLight { Centre = Along(tilesAway), ReachInTiles = 1 });
        return new TestCharacter { Centre = Along(tilesAway) };
    }

    private static Vector2 Along(float tilesAway) => new(Tiles.ToPixels(tilesAway), 0);
}
