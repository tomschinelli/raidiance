using System;
using System.Collections.Generic;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Controls the Strike of a Stalker: it waits, comes near, winds up and lunges at the Raider.
/// </summary>
/// <remarks>
/// <para>The Stalker goes through Light to come near, if that is necessary. The direction of the lunge does not change
/// after the wind-up starts. Thus, a Raider can step away. The lunge hits the first Raider that it touches, and a wall
/// stops it.</para>
/// <para><see cref="StalkerMind"/> uses this class. <see cref="StrikeTurns"/> tells it if a different Enemy attacks the
/// Raider at this moment.</para>
/// </remarks>
public sealed class Striking(LevelOverseer levelOverseer, Paths paths, Random random, StrikeTurns turns)
{
    private const float ShortestWaitSeconds = 1;
    private const float LongestWaitSeconds = 3;
    // How much faster the wait passes while the Raider is in Darkness or looks away.
    private const float SoonerTimes = 2;
    // How soon it tries again if there was no way to them.
    private const float SecondsBetweenTries = 0.25f;
    private const float WindUpSeconds = 0.4f;
    private const float LungeTilesPerSecond = 25;
    private const float ReachInTiles = 6;
    // Past where the Raider stood, to catch one who only backs off, but still close enough to Sense them after a miss.
    private const float PastThemInTiles = 1.5f;
    // Between the centres. A little more than where their bodies stop each other, which have a radius of 14 pixels each.
    private const float TouchesWithinInTiles = 0.94f;
    // Half a pixel less than its body, or it would never lunge along a wall that it touches.
    private const float NeedsRoomInPixels = 13.5f;
    // Off by more than this from where the lunge should have got it, something stopped it. Others who push it apart
    // from them do less.
    private const float StoppedTilesPerSecond = 4;

    private readonly OffLimits _hurtRadii = OffLimits.HurtRadii(levelOverseer);
    private float _secondsToWait = NewWait(random);
    private float _windUpSecondsLeft;
    private float _lungePixelsLeft;
    private Vector2 _direction;
    private Vector2? _shouldBeAt;

    /// <summary>Whether it stands still, about to lunge.</summary>
    public bool IsWindingUp => _windUpSecondsLeft > 0;

    public bool IsLunging => !IsWindingUp && _lungePixelsLeft > 0;

    /// <summary>Whether it is on its way to where it can wind up.</summary>
    public bool IsApproaching { get; private set; }

    /// <summary>The Raider whom its lunge hit in this very tick.</summary>
    public ICharacter? Struck { get; private set; }

    /// <summary>To be called at the start of every tick.</summary>
    public void StartTick() => Struck = null;

    /// <summary>Gives up on this Strike and waits anew before the next.</summary>
    public void Interrupt()
    {
        _secondsToWait = NewWait(random);
        _windUpSecondsLeft = 0;
        _lungePixelsLeft = 0;
        _shouldBeAt = null;
        IsApproaching = false;
        turns.Release(this);
    }

    /// <summary>Whether it could lunge at them from where it is, if nothing is in the way.</summary>
    public static bool IsWithinReach(ICharacter self, ICharacter raider) =>
        self.Centre.DistanceTo(raider.Centre) <= Tiles.ToPixels(ReachInTiles);

    /// <summary>To be called every tick in which it is close enough to a Raider to look for an opening.</summary>
    public void Wait(ICharacter self, ICharacter raider, float seconds)
    {
        var isOpening = !levelOverseer.IsInLastingLight(raider.Centre) || !levelOverseer.IsInLineOfSight(raider, self.Centre);
        _secondsToWait -= isOpening ? seconds * SoonerTimes : seconds;
    }

    /// <summary>
    /// Once it has waited long enough, the direction to walk in to come within reach, or zero as it starts to wind up.
    /// Nothing if it is not time yet or there is no straight way to them outside of Hurt Radii.
    /// </summary>
    public Vector2? Approach(ICharacter self, ICharacter raider)
    {
        IsApproaching = false;
        // It keeps circling until the one who attacks them is done.
        if (_secondsToWait > 0 || turns.IsTakenFromBy(raider, this))
        {
            return null;
        }

        var (from, to) = (self.Centre, raider.Centre);
        // Right up to their body and no further, as there may be no room for its own beside a wall they stand at.
        var isOpen = paths.IsOpenForBody(from, to.MoveToward(from, Tiles.ToPixels(TouchesWithinInTiles)), NeedsRoomInPixels);
        if (!isOpen || _hurtRadii.IsOnTheWay(from, to.MoveToward(from, Tiles.ToPixels(ReachInTiles))))
        {
            _secondsToWait = SecondsBetweenTries;
            return null;
        }

        _direction = from.DirectionTo(to);
        if (!IsWithinReach(self, raider))
        {
            IsApproaching = true;
            return _direction;
        }

        turns.Take(raider, this);
        _windUpSecondsLeft = WindUpSeconds;
        _lungePixelsLeft = from.DistanceTo(to) + Tiles.ToPixels(PastThemInTiles);
        return Vector2.Zero;
    }

    /// <summary>Stands still for this tick; returns the direction to face.</summary>
    public Vector2 WindUp(float seconds)
    {
        _windUpSecondsLeft -= seconds;
        return _direction;
    }

    /// <summary>The velocity to lunge with in this tick, which is the last one if it touches a Raider or was stopped.</summary>
    public Vector2 Lunge(ICharacter self, IEnumerable<ICharacter> raiders, float seconds)
    {
        var step = Mathf.Min(Tiles.ToPixels(LungeTilesPerSecond) * seconds, _lungePixelsLeft);
        // Before it counts as stopped, because it may be the Raider's own body that did.
        foreach (var raider in raiders)
        {
            if (PixelsUntilTouching(self.Centre, raider.Centre) is { } pixels && pixels <= step)
            {
                (Struck, step) = (raider, pixels);
            }
        }

        var isStopped = _shouldBeAt is { } spot
            && self.Centre.DistanceTo(spot) > Tiles.ToPixels(StoppedTilesPerSecond) * seconds;
        if (Struck is not null || isStopped)
        {
            Interrupt();
            return Struck is null ? Vector2.Zero : _direction * step / seconds;
        }

        _shouldBeAt = self.Centre + _direction * step;
        _lungePixelsLeft -= step;
        if (!IsLunging)
        {
            Interrupt();
        }

        return _direction * step / seconds;
    }

    /// <summary>Nothing if the lunge goes past them or away from them.</summary>
    private float? PixelsUntilTouching(Vector2 self, Vector2 raider)
    {
        var towards = (raider - self).Dot(_direction);
        var aside = (raider - self).Cross(_direction);
        var touching = Tiles.ToPixels(TouchesWithinInTiles);
        return towards > 0 && Mathf.Abs(aside) < touching
            ? Mathf.Max(0, towards - Mathf.Sqrt(touching * touching - aside * aside))
            : null;
    }

    private static float NewWait(Random random) =>
        Mathf.Lerp(ShortestWaitSeconds, LongestWaitSeconds, random.NextSingle());
}
