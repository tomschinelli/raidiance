using System;
using System.Linq;
using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// How an Enemy looks for whoever made a Sighting: it goes there, through Light if need be, and then for a while
/// from one dark spot around it to the next. Held up on its way, it looks around where it got to instead.
/// </summary>
public sealed class Searching(LevelOverseer levelOverseer, Vector2 sighting, Random random)
{
    private const float RadiusInTiles = 4;
    // Once it is there.
    private const float Seconds = 8;
    // How many spots to look at before waiting a moment, when most of what is around it is lit or behind walls.
    private const int SpotsToTry = 10;
    private const float WaitSeconds = 0.5f;

    private readonly Errand _toSighting = new(sighting);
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
        if (_searchedAround is null && !_toSighting.IsOver(self, seconds))
        {
            return self.Centre.DirectionTo(sighting);
        }

        var around = _searchedAround ??= self.Centre;
        _secondsLeft -= seconds;
        _waitSeconds -= seconds;
        if (_waitSeconds > 0)
        {
            return Vector2.Zero;
        }

        if (_errand is null || _errand.IsOver(self, seconds))
        {
            _errand = FindDarkSpot(self, around) is { } spot ? new Errand(spot) : null;
        }

        if (_errand is null)
        {
            _waitSeconds = WaitSeconds;
            return Vector2.Zero;
        }

        return self.Centre.DirectionTo(_errand.Goal);
    }

    private Vector2? FindDarkSpot(ICharacter self, Vector2 around) => Enumerable.Range(0, SpotsToTry)
        .Select(_ => (Vector2?)random.SpotAround(around, RadiusInTiles))
        .FirstOrDefault(spot => !levelOverseer.IsExposed(spot!.Value) && levelOverseer.IsClear(self.Centre, spot.Value));
}
