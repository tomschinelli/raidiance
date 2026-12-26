using Godot;
using Raidiance.Enemies;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Tests;

internal sealed record TestCharacter : ICharacter
{
    public Vector2 Centre { get; init; }
    public float Aim { get; init; }
    public float FieldOfViewInDegrees { get; init; } = 90;
    public bool IsLightAverse { get; init; }

    /// <summary>Can change, because an Enemy knows a Raider who is Downed as the one they were before.</summary>
    public bool IsDowned { get; set; }

    /// <summary>At the middle of the Level, facing right.</summary>
    public static TestCharacter Stalker() => new()
    {
        FieldOfViewInDegrees = 120,
        IsLightAverse = true,
    };
}

/// <summary>A test that checks one of them names it itself, so that one can tune the game without breaking a test.</summary>
internal sealed record TestStalkerNumbers : IStalkerNumbers
{
    public float TilesPerSecond { get; init; } = 6.375f;
    public float ChasingTilesPerSecond { get; init; } = 8.25f;
    public float ShortestWaitSeconds { get; init; } = 1;
    public float LongestWaitSeconds { get; init; } = 3;
    public float WindUpSeconds { get; init; } = 0.4f;
    public float ReachInTiles { get; init; } = 6;
    public float LungeTilesPerSecond { get; init; } = 25;
    public float LungePastThemInTiles { get; init; } = 1.5f;
    public float StaggerSeconds { get; init; } = 0.6f;
    public float RetreatSeconds { get; init; } = 2;
    public float RetreatSecondsAfterStrike { get; init; } = 0.25f;
    public float RetreatFurtherAwayInTiles { get; init; } = 5;
    public float SearchSeconds { get; init; } = 8;
}

internal static class TestStalkerMind
{
    public static StalkerMind In(
        TestSurroundings surroundings,
        LevelOverseer? levelOverseer = null,
        IStalkerNumbers? numbers = null,
        Vector2 startingSpot = default,
        int seed = 1,
        StalkerStrikeTurns? turns = null,
        bool strikes = true) => new(
            levelOverseer ?? new LevelOverseer(surroundings),
            new Paths(surroundings),
            startingSpot,
            new Random(seed),
            turns ?? new StalkerStrikeTurns(),
            numbers ?? new TestStalkerNumbers(),
            strikes);
}

internal sealed class TestDownedRaider : IRevivable
{
    public long PlayerId => 9;

    public bool CanBeRevived => TimesStoodUp == 0;

    public int TimesStoodUp { get; private set; }

    public void StandUp() => TimesStoodUp++;
}

internal sealed record TestLight : ILightSource
{
    public Vector2 Centre { get; init; }
    public float ReachInTiles { get; init; }
    public float HurtRadiusInTiles { get; init; }
    public float HurtPerSecondAtCentre { get; init; }
    public Spread Spread { get; init; } = Spread.AllRound;
    public bool IsBrief { get; init; }
}

/// <summary>What blocks is either a box or stands upright across the whole Level, at some x.</summary>
internal sealed class TestSurroundings : ISurroundings
{
    private const float FarAwayInTiles = 1000;
    private const float ThinInTiles = 0.01f;

    private readonly List<ILightSource> _lightSources = [];
    private readonly List<(Obstacle Obstacle, bool BlocksLineOfSight)> _placed = [];

    public IEnumerable<ILightSource> LightSources => _lightSources;

    public IReadOnlyList<Obstacle> Obstacles => [.. _placed.Select(placed => placed.Obstacle)];

    public void Add(ILightSource light) => _lightSources.Add(light);

    public void Remove(ILightSource light) => _lightSources.Remove(light);

    /// <summary>Someone who stands in a Light that hurts no one, measured in tiles.</summary>
    public TestCharacter AddLitRaider(float x, float y = 0, float reach = 1)
    {
        var raider = new TestCharacter { Centre = new Vector2(x, y) * Tiles.PixelsPerTile };
        Add(new TestLight { Centre = raider.Centre, ReachInTiles = reach });
        return raider;
    }

    public void AddWallAt(float x) => Place(Across(x), castsShadow: true, blocksLineOfSight: true);

    public void AddStandingLightSourceAt(float x) => Place(Across(x), castsShadow: true, blocksLineOfSight: false);

    /// <summary>Like a wall or a crate, measured in tiles.</summary>
    public void AddBox(float x, float y, float width, float height) =>
        Place(new Rect2(x, y, width, height), castsShadow: true, blocksLineOfSight: true);

    /// <summary>In the way, but Light and Line of Sight go over it.</summary>
    public void AddLowBox(float x, float y, float width, float height) =>
        Place(new Rect2(x, y, width, height), castsShadow: false, blocksLineOfSight: false);

    public void RemoveLastBox() => _placed.RemoveAt(_placed.Count - 1);

    public bool IsLightBlocked(Vector2 from, Vector2 to) =>
        _placed.Any(placed => placed.Obstacle.CastsShadow && placed.Obstacle.IsBetween(from, to));

    public bool IsLineOfSightBlocked(Vector2 from, Vector2 to) =>
        _placed.Any(placed => placed.BlocksLineOfSight && placed.Obstacle.IsBetween(from, to));

    private static Rect2 Across(float x) =>
        new(x / Tiles.PixelsPerTile, -FarAwayInTiles, ThinInTiles, 2 * FarAwayInTiles);

    private void Place(Rect2 inTiles, bool castsShadow, bool blocksLineOfSight)
    {
        var (from, to) = (inTiles.Position * Tiles.PixelsPerTile, inTiles.End * Tiles.PixelsPerTile);
        Vector2[] corners = [from, new(to.X, from.Y), to, new(from.X, to.Y)];
        _placed.Add((new Obstacle(corners, radius: 0, isInTheWay: true, castsShadow), blocksLineOfSight));
    }
}
