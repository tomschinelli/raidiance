using System;
using System.Linq;
using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// How an Enemy looks for whoever made a Sighting: it goes there, through Light rather than a long way around, and
/// then for a while from one dark spot around it to the next. Held up on its way, or where the Sighting is out of
/// reach, it looks around where it got to instead.
/// </summary>
public sealed class Searching(LevelOverseer levelOverseer, Paths paths, Vector2 sighting, Random random)
{
    private const float RadiusInTiles = 4;
    // Once it is there.
    private const float Seconds = 8;
    // How many spots to look at before waiting a moment, when most of what is around it is lit or behind walls.
    private const int SpotsToTry = 10;
    private const float WaitSeconds = 0.5f;

    private readonly LeavingLight _leavingLight = new(levelOverseer, paths);
    private Errand _toSighting = new(paths, sighting, Paths.MindsLight);
    private bool _couldGetThere = true;
    private int _knownVersion;
    private Vector2? _searchedAround;
    private float _secondsLeft = Seconds;
    private Errand? _errand;
    private float _waitSeconds;

    public Vector2 Sighting => sighting;

    /// <summary>Whether it has looked for long enough.</summary>
    public bool IsOver => _secondsLeft <= 0;

    /// <summary>The direction to walk in, or zero to wait. To be asked once every tick.</summary>
    public Vector2 Heading(ICharacter self, float seconds)
    {
        if (_searchedAround is not null && HasWayOpened(self))
        {
            _searchedAround = null;
        }

        if (_searchedAround is null && _toSighting.Heading(self, seconds) is { } towards)
        {
            _couldGetThere = _toSighting.PathFor(self).GetsThere;
            _knownVersion = paths.Version;
            return towards;
        }

        var around = _searchedAround ??= self.Centre;
        _secondsLeft -= seconds;
        if (_errand is not null && !paths.IsLit(_errand.Goal) && _errand.Heading(self, seconds) is { } onwards)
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

        return _errand?.Heading(self, seconds) ?? WaitInTheDark(self, seconds);
    }

    /// <summary>Whether it could not get to the Sighting, but can since something was moved or switched.</summary>
    private bool HasWayOpened(ICharacter self)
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
        paths.IsLit(self.Centre)
            ? _leavingLight.Heading(self, seconds, isGoodSpot: _ => true) ?? Vector2.Zero
            : Vector2.Zero;

    private Errand? FindErrand(ICharacter self, Vector2 around)
    {
        if (FindDarkSpot(self, around) is not { } spot)
        {
            return null;
        }

        var errand = new Errand(paths, spot, Paths.ShunsLight);
        return errand.PathFor(self).EntersLight ? null : errand;
    }

    private Vector2? FindDarkSpot(ICharacter self, Vector2 around) => Enumerable.Range(0, SpotsToTry)
        .Select(_ => (Vector2?)random.SpotAround(around, RadiusInTiles))
        .FirstOrDefault(spot => !paths.IsLit(spot!.Value)
            && paths.HasRoom(spot.Value)
            && levelOverseer.IsClear(self.Centre, spot.Value));
}
