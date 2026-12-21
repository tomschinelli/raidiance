using System;
using System.Linq;
using Godot;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// How an Enemy gets out of the Light it stands in: to the nearest dark spot. Where there is none in reach, it at
/// least leaves the Hurt Radius.
/// </summary>
/// <param name="settlesForLessHarm">Whether it goes where it hurts least if there is no way out of the Hurt Radius either.</param>
public sealed class LeavingLight(LevelOverseer levelOverseer, Paths paths, bool settlesForLessHarm = false)
{
    // Looking all around for Darkness in vain is a lot of work.
    private const float SecondsBetweenLooks = 1;

    private Errand? _errand;
    private float _secondsUntilLook;
    private int _knownVersion;

    /// <summary>The direction to walk in, or nothing if there is no better spot. To be asked every tick it is in Light.</summary>
    /// <param name="goodSpots">What else the dark spot has to be; each further one only counts if no spot fits the ones before.</param>
    public Vector2? Heading(ICharacter self, float seconds, params Predicate<Vector2>[] goodSpots)
    {
        _secondsUntilLook -= seconds;
        if (_knownVersion != paths.Version || (_errand is null && _secondsUntilLook <= 0))
        {
            _knownVersion = paths.Version;
            _secondsUntilLook = SecondsBetweenLooks;
            _errand = FindErrand(self.Centre, goodSpots);
        }

        var heading = _errand?.Heading(self, seconds);
        _errand = heading is null ? null : _errand;
        return heading;
    }

    /// <summary>Forgets where it was going, for once it is out.</summary>
    public void Interrupt()
    {
        _errand = null;
        _secondsUntilLook = 0;
    }

    private Errand? FindErrand(Vector2 self, Predicate<Vector2>[] goodSpots)
    {
        var isHurt = levelOverseer.HurtAt(self) > 0;
        var outside = goodSpots.Select(isGood => paths.NearestDarkSpot(self, isGood)).FirstOrDefault(spot => spot is not null)
            ?? (isHurt ? paths.NearestUnhurtSpot(self) : null);
        if (outside is { } spot)
        {
            return new Errand(paths, spot, Paths.ShunsLight);
        }

        return isHurt && settlesForLessHarm
            ? new Errand(paths, paths.LeastHarmfulSpot(self), Paths.ShunsLight, mayEndHurt: true)
            : null;
    }
}
