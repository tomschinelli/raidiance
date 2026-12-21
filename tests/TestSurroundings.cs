using Godot;
using Raidiance.Sight;

namespace Raidiance.Tests;

internal sealed record TestCharacter : ICharacter
{
    public Vector2 Centre { get; init; }
    public float Aim { get; init; }
    public float FieldOfViewInDegrees { get; init; } = 90;
    public bool IsLightAverse { get; init; }
}

internal sealed record TestLight : ILightSource
{
    public Vector2 Centre { get; init; }
    public float ReachInTiles { get; init; }
    public float HurtRadiusInTiles { get; init; }
    public float HurtPerSecondAtCentre { get; init; }
    public Spread Spread { get; init; } = Spread.AllRound;
}

/// <summary>Everything that blocks stands upright across the whole Level, at some x.</summary>
internal sealed class TestSurroundings : ISurroundings
{
    private readonly List<ILightSource> _lightSources = [];
    private readonly List<float> _castingShadow = [];
    private readonly List<float> _blockingLineOfSight = [];

    public IEnumerable<ILightSource> LightSources => _lightSources;

    public void Add(ILightSource light) => _lightSources.Add(light);

    public void Remove(ILightSource light) => _lightSources.Remove(light);

    public void AddWallAt(float x)
    {
        _castingShadow.Add(x);
        _blockingLineOfSight.Add(x);
    }

    public void AddStandingLightSourceAt(float x) => _castingShadow.Add(x);

    public bool IsLightBlocked(Vector2 from, Vector2 to) => IsAnyBetween(_castingShadow, from, to);

    public bool IsLineOfSightBlocked(Vector2 from, Vector2 to) => IsAnyBetween(_blockingLineOfSight, from, to);

    private static bool IsAnyBetween(List<float> blockers, Vector2 from, Vector2 to) =>
        blockers.Any(x => (from.X < x) != (to.X < x));
}
