using System;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Moves an Enemy back into the dark after Light hurt it. It stays there for a short time.
/// </summary>
/// <remarks>
/// <para>After an attack by a Raider, the Enemy goes away from that Raider. After a Strike, it only goes out of the
/// Light. If there is no Darkness, it does not Retreat.</para>
/// <para><see cref="StalkerMind"/> starts the Retreat, and <see cref="LeavingLight"/> finds the dark spot.</para>
/// </remarks>
public sealed class Retreating(LevelOverseer levelOverseer, Paths paths)
{
    // Once it is in the dark, however long it took to get there.
    private const float Seconds = 2;
    private const float SecondsAfterStrike = 0.25f;
    private const float FurtherAwayInTiles = 5;

    private readonly LeavingLight _leavingLight = new(levelOverseer, paths);
    private float _secondsLeft;
    private bool _isFromHurt;
    private Predicate<Vector2>[] _goodSpots = [];

    public bool IsOver => _secondsLeft <= 0;

    /// <summary>Whether it retreats because Light hurt it, and not just after a Strike.</summary>
    public bool IsFromHurt => !IsOver && _isFromHurt;

    /// <summary>Starts to retreat from whoever attacked it, which may cut an earlier retreat short.</summary>
    public void StartAwayFrom(Vector2 attacker, Vector2 self)
    {
        var farEnough = self.DistanceTo(attacker) + Tiles.ToPixels(FurtherAwayInTiles);
        // Not past the attacker, unless that is the only way into the dark.
        bool IsAway(Vector2 spot) => spot.DistanceTo(attacker) >= farEnough && spot.DistanceTo(self) < spot.DistanceTo(attacker);

        Start(Seconds, isFromHurt: true, IsAway, _ => true);
        _leavingLight.Interrupt();
    }

    /// <summary>Starts to retreat from the steady Light it stands in, to wherever it is dark.</summary>
    public void StartFromLight() => Start(Seconds, isFromHurt: true, _ => true);

    /// <summary>Starts to get out of the Light after a Strike, to come back as soon as it is out.</summary>
    public void PullBack() => Start(SecondsAfterStrike, isFromHurt: false, _ => true);

    // PROTOTYPE
    public void Cancel() => _secondsLeft = 0;

    private void Start(float seconds, bool isFromHurt, params Predicate<Vector2>[] goodSpots)
    {
        _secondsLeft = seconds;
        _isFromHurt = isFromHurt;
        _goodSpots = goodSpots;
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
