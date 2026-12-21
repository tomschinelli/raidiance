using System;
using Godot;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// How an Enemy gets out of the Light it stands in: to the nearest dark spot. Where there is none in reach, it at
/// least leaves the Hurt Radius.
/// </summary>
public sealed class LeavingLight(LevelOverseer levelOverseer, Paths paths)
{
    // Looking all around for Darkness in vain is a lot of work.
    private const float SecondsBetweenLooks = 1;

    private Errand? _errand;
    private float _secondsUntilLook;
    private int _knownVersion;

    /// <summary>The direction to walk in, or nothing if there is no better spot. To be asked every tick it is in Light.</summary>
    /// <param name="isGoodSpot">What else the dark spot has to be.</param>
    public Vector2? Heading(ICharacter self, float seconds, Predicate<Vector2> isGoodSpot)
    {
        _secondsUntilLook -= seconds;
        if (_knownVersion != paths.Version || (_errand is null && _secondsUntilLook <= 0))
        {
            _knownVersion = paths.Version;
            _secondsUntilLook = SecondsBetweenLooks;
            _errand = FindSpot(self, isGoodSpot) is { } spot ? new Errand(paths, spot, Paths.ShunsLight) : null;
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

    private Vector2? FindSpot(ICharacter self, Predicate<Vector2> isGoodSpot) =>
        paths.NearestDarkSpot(self.Centre, isGoodSpot)
        ?? (levelOverseer.HurtAt(self.Centre) > 0 ? paths.NearestUnhurtSpot(self.Centre) : null);
}
