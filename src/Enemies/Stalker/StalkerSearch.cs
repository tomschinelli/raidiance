using System;
using Godot;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Moves a Stalker that looks for a Raider it lost. The Stalker goes to the Sighting, and then from one dark spot to the
/// next around it.
/// </summary>
/// <remarks>
/// <para>On the way to the Sighting, the Stalker goes through Light if the path around it is much longer. If it cannot
/// get to the Sighting, it looks around at the spot where it stopped.</para>
/// <para><see cref="StalkerMind"/> makes a new object of this class for each Sighting.</para>
/// </remarks>
public sealed class StalkerSearch(
    LevelOverseer levelOverseer, Paths paths, Vector2 sighting, Random random, IStalkerNumbers numbers)
{
    // Before it looks around again where it found nowhere to go.
    private const float WaitSeconds = 0.5f;

    private readonly DarkSpots _darkSpots = new(levelOverseer, paths, random);
    private readonly LeavingLight _leavingLight = new(levelOverseer, paths, settlesForLessHarm: true);
    private Errand _toSighting = new(paths, sighting, Paths.MindsLight);
    private bool _couldGetThere = true;
    private int _knownVersion;
    private Vector2? _searchedAround;
    private float _secondsLeft = numbers.SearchSeconds;
    private Errand? _errand;
    private float _waitSeconds;

    /// <summary>Whether it is at the Sighting, or as close as it could get.</summary>
    public bool IsLookingAround => _searchedAround is not null;

    /// <summary>Whether it has looked for long enough.</summary>
    public bool IsOver => _secondsLeft <= 0;

    /// <summary>The direction to walk in, or zero to wait. To be asked once every tick.</summary>
    public Vector2 WalkOn(ICharacter self, float seconds)
    {
        if (_searchedAround is not null && RetryAndTellWhetherWayOpened(self))
        {
            _searchedAround = null;
        }

        if (_searchedAround is null && _toSighting.WalkOn(self, seconds) is { } towards)
        {
            _couldGetThere = _toSighting.PathFor(self).GetsThere;
            _knownVersion = paths.Version;
            return towards;
        }

        var around = _searchedAround ??= self.Centre;
        _secondsLeft -= seconds;
        if (_errand is not null && !paths.IsInOrNearLight(_errand.Goal) && _errand.WalkOn(self, seconds) is { } onwards)
        {
            return onwards;
        }

        _errand = null;
        _waitSeconds -= seconds;
        if (_waitSeconds <= 0)
        {
            _errand = FindErrand(self, around);
            _waitSeconds = _errand is null ? WaitSeconds : 0;
        }

        return _errand?.WalkOn(self, seconds) ?? WaitInTheDark(self, seconds);
    }

    // --- Helpers ---

    /// <summary>Whether it could not get to the Sighting, but can since something was moved or switched.</summary>
    private bool RetryAndTellWhetherWayOpened(ICharacter self)
    {
        if (_couldGetThere || _knownVersion == paths.Version)
        {
            return false;
        }

        _toSighting = new Errand(paths, sighting, Paths.MindsLight);
        _couldGetThere = _toSighting.PathFor(self).GetsThere;
        _knownVersion = paths.Version;
        return _couldGetThere;
    }

    private Vector2 WaitInTheDark(ICharacter self, float seconds) =>
        paths.IsInOrNearLight(self.Centre)
            ? _leavingLight.WalkOn(self, seconds, _ => true) ?? Vector2.Zero
            : Vector2.Zero;

    private Errand? FindErrand(ICharacter self, Vector2 around)
    {
        if (_darkSpots.FindAround(around, inViewOf: self.Centre) is not { } spot)
        {
            return null;
        }

        var errand = new Errand(paths, spot, Paths.ShunsLight);
        return errand.PathFor(self).EntersLight ? null : errand;
    }
}
