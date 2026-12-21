using System;
using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// How an Enemy that was hurt falls back: into the dark, away from the Raider who shot it if it was a Shot, where it
/// stays for a moment. Without any Darkness to go to, it does not retreat.
/// </summary>
public sealed class Retreating(LevelOverseer levelOverseer, Paths paths)
{
    // Once it is in the dark, however long it took to get there.
    private const float Seconds = 2;
    private const float FurtherAwayInTiles = 5;

    private readonly LeavingLight _leavingLight = new(levelOverseer, paths);
    private float _secondsLeft;
    private Predicate<Vector2>[] _goodSpots = [];

    public bool IsOver => _secondsLeft <= 0;

    /// <summary>Starts to retreat from whoever shot it, which may cut an earlier retreat short.</summary>
    public void StartAwayFrom(Vector2 shooter, Vector2 self)
    {
        var farEnough = self.DistanceTo(shooter) + Tiles.ToPixels(FurtherAwayInTiles);
        // Not past the shooter, unless that is the only way into the dark.
        bool IsAway(Vector2 spot) => spot.DistanceTo(shooter) >= farEnough && spot.DistanceTo(self) < spot.DistanceTo(shooter);

        _secondsLeft = Seconds;
        _goodSpots = [IsAway, _ => true];
        _leavingLight.Interrupt();
    }

    /// <summary>Starts to retreat from the steady Light it stands in, to wherever it is dark.</summary>
    public void StartFromLight()
    {
        _secondsLeft = Seconds;
        _goodSpots = [_ => true];
    }

    /// <summary>The direction to walk in, zero to stay in the dark, or nothing once it is over.</summary>
    public Vector2? Heading(ICharacter self, float seconds)
    {
        var heading = _leavingLight.Heading(self, seconds, _goodSpots);
        if (levelOverseer.IsInLastingLight(self.Centre))
        {
            _secondsLeft = heading is null ? 0 : _secondsLeft;
            return heading;
        }

        _secondsLeft -= seconds;
        if (IsOver)
        {
            _leavingLight.Interrupt();
            return null;
        }

        return heading ?? Vector2.Zero;
    }
}
