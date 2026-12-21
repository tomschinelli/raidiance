using System;
using System.Linq;
using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// How an Enemy that knows of no Raider passes the time: from one dark spot around its starting spot to the
/// next, with a rest in between. From further away it first comes back, through Light if need be. Where Light is
/// switched on over it, it leaves.
/// </summary>
public sealed class Wandering(LevelOverseer levelOverseer, Paths paths, Vector2 startingSpot, Random random)
{
    public const float RadiusInTiles = 4;

    private const float LeastRestSeconds = 0.5f;
    private const float MostRestSeconds = 2;
    // How many spots to look at before resting where it is, when most of what is around it is lit.
    private const int SpotsToTry = 10;

    private readonly LeavingLight _leavingLight = new(levelOverseer, paths);
    private Errand? _errand;
    private bool _isComingBack;
    private float _restSeconds;

    /// <summary>The direction to walk in, or zero to rest.</summary>
    public Vector2 Heading(ICharacter self, float seconds)
    {
        // On its way through Light into the dark it just goes on.
        if (paths.IsLit(self.Centre) && (_errand is null || paths.IsLit(_errand.Goal)))
        {
            Interrupt();
            return _leavingLight.Heading(self, seconds, isGoodSpot: _ => true) ?? Vector2.Zero;
        }

        if (_restSeconds > 0)
        {
            _restSeconds -= seconds;
            return Vector2.Zero;
        }

        if (_errand is null && FindDarkSpot() is { } spot)
        {
            _errand = new Errand(paths, spot, Paths.ShunsLight);
            _isComingBack = !IsAtHome(self);
        }

        if (_errand is null
            // Coming back it may, right up to the end, or it would turn around halfway through Light close to home.
            || (!_isComingBack && _errand.PathFor(self).EntersLight)
            || _errand.Heading(self, seconds) is not { } heading)
        {
            Rest();
            return Vector2.Zero;
        }

        return heading;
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
        .Select(_ => (Vector2?)random.SpotAround(startingSpot, RadiusInTiles))
        .FirstOrDefault(spot => !paths.IsLit(spot!.Value)
            && paths.HasRoom(spot.Value)
            // There is room outside of the Level too.
            && levelOverseer.IsClear(startingSpot, spot.Value));

    private bool IsAtHome(ICharacter self) => self.Centre.DistanceTo(startingSpot) <= Tiles.ToPixels(RadiusInTiles);
}
