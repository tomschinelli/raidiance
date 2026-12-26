using System;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Moves a Stalker that knows of no Raider. The Stalker walks from one dark spot to the next near its starting spot, and
/// rests between them.
/// </summary>
/// <remarks>
/// <para>If the Stalker is far from its starting spot, it goes back first. It goes through Light only if that is
/// necessary. If someone switches on a Light above it, it goes away.</para>
/// <para><see cref="StalkerMind"/> uses this class.</para>
/// </remarks>
public sealed class StalkerWander(LevelOverseer levelOverseer, Paths paths, Vector2 startingSpot, Random random)
{
    private const float LeastRestSeconds = 0.5f;
    private const float MostRestSeconds = 2;

    private readonly DarkSpots _darkSpots = new(levelOverseer, paths, random);
    private readonly LeavingLight _leavingLight = new(levelOverseer, paths, settlesForLessHarm: true);
    private Errand? _errand;
    private bool _isComingBack;
    private float _restSeconds;

    /// <summary>The direction to walk in, or zero to rest.</summary>
    public Vector2 WalkOn(ICharacter self, float seconds)
    {
        // On its way through Light into the dark it just goes on.
        if (paths.IsInOrNearLight(self.Centre) && (_errand is null || paths.IsInOrNearLight(_errand.Goal)))
        {
            Interrupt();
            return _leavingLight.WalkOn(self, seconds, _ => true) ?? Vector2.Zero;
        }

        if (_restSeconds > 0)
        {
            _restSeconds -= seconds;
            return Vector2.Zero;
        }

        if (_errand is null && _darkSpots.FindAround(startingSpot, inViewOf: startingSpot) is { } spot)
        {
            _errand = new Errand(paths, spot, Paths.ShunsLight);
            _isComingBack = !IsAtHome(self);
        }

        // Only on its way back may it go into Light, and then to the end, or it would turn back in the middle of it.
        if (_errand is null
            || (!_isComingBack && _errand.PathFor(self).EntersLight)
            || _errand.WalkOn(self, seconds) is not { } heading)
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

    // --- Helpers ---

    private void Rest()
    {
        _errand = null;
        _restSeconds = Mathf.Lerp(LeastRestSeconds, MostRestSeconds, random.NextSingle());
    }

    private bool IsAtHome(ICharacter self) => self.Centre.DistanceTo(startingSpot) <= Tiles.ToPixels(DarkSpots.WithinInTiles);
}
