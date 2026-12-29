using System;
using System.Linq;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Moves an Enemy out of the Light to the nearest dark spot. If there is no dark spot in reach, the Enemy goes out of
/// the Hurt Radius as a minimum.
/// </summary>
/// <remarks>
/// <para>A different character can stop the Enemy, because paths ignore characters. Then the Enemy goes around that
/// character or to a different spot. If there is no other spot, it continues to push.</para>
/// <para><see cref="StalkerCircle"/>, <see cref="StalkerRetreat"/>, <see cref="StalkerSearch"/> and <see cref="StalkerWander"/> use this
/// class.</para>
/// </remarks>
/// <param name="settlesForLessHarm">Whether it goes where it hurts least if there is no way out of the Hurt Radius either.</param>
public sealed class LeavingLight(LevelOverseer levelOverseer, Paths paths, bool settlesForLessHarm = false)
{
    // Looking all around for Darkness in vain is a lot of work.
    private const float SecondsBetweenLooks = 1;
    // Between its centre and that of whoever is in its way, whom it touches.
    private const float InTheWayInTiles = 0.9f;

    private readonly Paths _paths = paths;
    // With whoever turned out to be in its way since it set out.
    private Paths _pathsPastBodies = paths;
    private Errand? _errand;
    private Vector2 _lastHeading;
    private float _secondsUntilLook;
    private int _knownVersion;

    /// <summary>The direction to walk in, or nothing if there is no better spot. To be asked every tick it is in Light.</summary>
    /// <param name="goodSpots">What else the dark spot has to be; each further one only counts if no spot fits the ones before.</param>
    public Vector2? WalkOn(ICharacter self, float seconds, params Predicate<Vector2>[] goodSpots)
    {
        _secondsUntilLook -= seconds;
        if (_knownVersion != _paths.Version || (_errand is null && _secondsUntilLook <= 0))
        {
            _pathsPastBodies = _paths;
            Look(self, goodSpots);
        }

        var heading = _errand?.WalkOn(self, seconds);
        if (heading is null && _errand is not null)
        {
            // It may only have left the Hurt Radius so far.
            _pathsPastBodies = _errand.IsHeldUp
                ? _pathsPastBodies.WithBodyAt(self.Centre + _lastHeading * Tiles.ToPixels(InTheWayInTiles))
                : _paths;
            Look(self, goodSpots);
            heading = _errand?.WalkOn(self, seconds);
        }

        _errand = heading is null ? null : _errand;
        _lastHeading = heading ?? Vector2.Zero;
        return heading;
    }

    /// <summary>Forgets where it was going, for once it is out.</summary>
    public void Interrupt()
    {
        _errand = null;
        _secondsUntilLook = 0;
    }

    // --- Helpers ---

    private void Look(ICharacter self, Predicate<Vector2>[] goodSpots)
    {
        _knownVersion = _paths.Version;
        _secondsUntilLook = SecondsBetweenLooks;
        _errand = FindErrandOut(self.Centre, goodSpots);
        if (_errand is null && _pathsPastBodies != _paths)
        {
            _pathsPastBodies = _paths;
            _errand = FindErrandOut(self.Centre, goodSpots);
        }

        if (_errand is null && settlesForLessHarm && levelOverseer.HurtAt(self.Centre) > 0)
        {
            _errand = new Errand(_paths, _paths.LeastHarmfulSpot(self.Centre), Paths.ShunsLight, mayEndHurt: true);
        }
    }

    private Errand? FindErrandOut(Vector2 self, Predicate<Vector2>[] goodSpots)
    {
        // PROTOTYPE: the paths know nothing of the Lanterns, so a spot in the Light of one looks dark to them.
        var outside = goodSpots
            .Select(isGood => _pathsPastBodies.NearestDarkSpot(self, spot => isGood(spot) && !levelOverseer.IsInLastingLight(spot)))
            .FirstOrDefault(spot => spot is not null)
            ?? (levelOverseer.HurtAt(self) > 0 ? _pathsPastBodies.NearestUnhurtSpot(self) : null);
        return outside is { } spot ? new Errand(_pathsPastBodies, spot, Paths.ShunsLight) : null;
    }
}
