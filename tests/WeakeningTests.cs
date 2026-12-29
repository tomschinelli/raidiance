using Godot;
using Raidiance.Enemies;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class WeakeningTests
{
    private const float SecondsToReveal = 10;
    private const float SecondsPerTick = 1 / 60f;

    private readonly TestSurroundings _surroundings = new();
    private readonly TestCharacter _enemy = new();
    private readonly EnemyGrid _grid = new(StalkerPatterns.Stalker);
    private readonly Weakening _weakening;

    public WeakeningTests() => _weakening = new Weakening(_grid, SecondsToReveal, new Random(1));

    [Fact]
    public void Lasting_Light_reveals_the_whole_grid_in_the_time_that_the_Enemy_sets()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 5 });

        StandFor(SecondsToReveal - 0.1f);
        Assert.InRange(_grid.RevealedShare, 0.9f, 0.99f);
        StandFor(0.2f);

        Assert.Equal(1, _grid.RevealedShare);
    }

    [Fact]
    public void A_grid_of_four_Sections_is_also_revealed_whole_in_the_time_that_the_Enemy_sets()
    {
        var pattern = StalkerPatterns.Stalker[0];
        var grid = new EnemyGrid(pattern, pattern, pattern, pattern);
        var weakening = new Weakening(grid, SecondsToReveal, new Random(1));
        _surroundings.Add(new TestLight { ReachInTiles = 5 });

        StandFor(SecondsToReveal - 0.1f, weakening);
        Assert.InRange(grid.RevealedShare, 0.9f, 0.999f);
        StandFor(0.2f, weakening);

        Assert.Equal(1, grid.RevealedShare);
    }

    [Fact]
    public void Two_Light_Sources_reveal_no_faster_than_one()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 5 });
        _surroundings.Add(new TestLight { ReachInTiles = 5 });

        StandFor(SecondsToReveal / 2);

        Assert.Equal(0.5f, _grid.RevealedShare, tolerance: 0.03f);
    }

    [Fact]
    public void Darkness_reveals_nothing()
    {
        _surroundings.Add(new TestLight { Centre = new Vector2(320, 0), ReachInTiles = 5 });

        StandFor(SecondsToReveal);

        Assert.Equal(0, _grid.RevealedShare);
    }

    [Fact]
    public void Shadow_reveals_nothing()
    {
        _surroundings.Add(new TestLight { Centre = new Vector2(320, 0), ReachInTiles = 20 });
        _surroundings.AddWallAt(x: 160);

        StandFor(SecondsToReveal);

        Assert.Equal(0, _grid.RevealedShare);
    }

    [Fact]
    public void The_brief_Light_of_a_Weapon_reveals_nothing()
    {
        _surroundings.Add(new TestLight { ReachInTiles = 5, IsBrief = true });

        StandFor(SecondsToReveal);

        Assert.Equal(0, _grid.RevealedShare);
    }

    [Fact]
    public void What_is_revealed_stays_when_the_Light_goes_away()
    {
        var light = new TestLight { ReachInTiles = 5 };
        _surroundings.Add(light);
        StandFor(SecondsToReveal / 2);
        var revealedInLight = _grid.RevealedShare;

        _surroundings.Remove(light);
        StandFor(SecondsToReveal);

        Assert.Equal(revealedInLight, _grid.RevealedShare);
    }

    private void StandFor(float seconds, Weakening? weakening = null)
    {
        var levelOverseer = new LevelOverseer(_surroundings);
        for (var tick = 0; tick < Mathf.RoundToInt(seconds / SecondsPerTick); tick++)
        {
            (weakening ?? _weakening).RevealIfInLight(_enemy, levelOverseer, SecondsPerTick);
        }
    }
}
