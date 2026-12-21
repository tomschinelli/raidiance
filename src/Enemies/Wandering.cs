using System;
using System.Linq;
using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// How an Enemy that knows of no Raider passes the time: from one dark spot around its starting spot to the
/// next, with a rest in between. From further away it first comes back, through Light if need be.
/// </summary>
public sealed class Wandering(LevelOverseer levelOverseer, Vector2 startingSpot, Random random)
{
    public const float RadiusInTiles = 4;

    private const float LeastRestSeconds = 0.5f;
    private const float MostRestSeconds = 2;
    // How many spots to look at before resting where it is, when most of what is around it is lit.
    private const int SpotsToTry = 10;
    private const float LookAheadInTiles = 0.5f;

    private Errand? _errand;
    private float _restSeconds;

    /// <summary>The direction to walk in, or zero to rest.</summary>
    public Vector2 Heading(ICharacter self, float seconds)
    {
        if (_restSeconds > 0)
        {
            _restSeconds -= seconds;
            return Vector2.Zero;
        }

        _errand ??= FindDarkSpot() is { } spot ? new Errand(spot) : null;
        if (_errand is null || _errand.IsOver(self, seconds) || WouldEnterLight(self, _errand.Goal))
        {
            Rest();
            return Vector2.Zero;
        }

        return self.Centre.DirectionTo(_errand.Goal);
    }

    /// <summary>Forgets where it was going, for when something else has moved it since.</summary>
    public void Interrupt()
    {
        _errand = null;
        _restSeconds = 0;
    }

    private void Rest()
    {
        _errand = null;
        _restSeconds = Mathf.Lerp(LeastRestSeconds, MostRestSeconds, random.NextSingle());
    }

    private Vector2? FindDarkSpot() => Enumerable.Range(0, SpotsToTry)
        .Select(_ => (Vector2?)AnySpotAround())
        .FirstOrDefault(spot => !levelOverseer.IsExposed(spot!.Value));

    // The root spreads the spots evenly instead of crowding them in the middle.
    private Vector2 AnySpotAround() => startingSpot + Vector2.FromAngle(random.NextSingle() * Mathf.Tau)
        * Tiles.ToPixels(RadiusInTiles) * Mathf.Sqrt(random.NextSingle());

    private bool WouldEnterLight(ICharacter self, Vector2 goal) =>
        self.Centre.DistanceTo(startingSpot) <= Tiles.ToPixels(RadiusInTiles)
        && !levelOverseer.IsExposed(self.Centre)
        && levelOverseer.IsExposed(self.Centre.MoveToward(goal, Tiles.ToPixels(LookAheadInTiles)));
}
