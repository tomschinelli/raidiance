using System;
using System.Linq;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Moves a Stalker around the Raider that it noticed. The Stalker stays in the dark, immediately outside the Light. If
/// the Raider is in Darkness, the Stalker stays a small distance away.
/// </summary>
/// <remarks>
/// <para>If Light or a wall is in the way, the Stalker turns back. If the Raider is far away, the Stalker first finds a
/// path to a spot where it can Circle.</para>
/// <para>If there is no Darkness, the Stalker does not Circle, and <see cref="GoingStraight"/> moves it to the Raider. If
/// the Raider is in a Hurt Radius or out of reach, the Stalker goes around immediately outside the Hurt Radius.</para>
/// <para><see cref="StalkerMind"/> uses this class to Chase and to Circle.</para>
/// </remarks>
public sealed class StalkerCircle(LevelOverseer levelOverseer, Paths paths, Random random)
{
    /// <summary>
    /// Between the centres, so a little over two Raider widths. A Raider in Darkness is only Sensed, so this
    /// has to stay within the range of that, with some to spare.
    /// </summary>
    public const float ClosestInTiles = 1.9f;

    // How far from the Raider it looks for the edge of the Light, unless it is further away itself: then that far
    // and a bit, as the Raider may be on the far side of a large Light.
    private const float LooksWithinInTiles = 16;
    private const float FurtherOutInTiles = 2;
    // How far ahead on its way round it picks the next spot, and how much closer that may be.
    private const float LeadInTiles = 0.5f;
    private const float CloserInTiles = 0.4f;
    private const float StraightCloserInTiles = 1;
    // Small enough to go after a Raider who walks away in Darkness before it no longer Senses them.
    private const float TooFarByInTiles = 0.1f;
    // Only comes closer where it could go on for this long, or it would dive into every thin Shadow it passes and be stuck.
    private const float ThinShadowInTiles = 2.5f;
    private const float RoomForItsBodyInTiles = 0.5f;
    // Slower than this for this long, something is in the way.
    private const float HeldUpTilesPerSecond = 0.5f;
    private const float HeldUpSeconds = 0.25f;
    // Further than this from where it could circle, it looks for a path there.
    private const float FarInTiles = 1;
    // Looking for the edge of the Light and a path there is too much work for every tick.
    private const float SecondsBetweenLooks = 0.5f;

    private readonly OffLimits _light = new(levelOverseer.IsInLastingLight, Paths.ShunsLight);
    private readonly OffLimits _hurtRadii = OffLimits.HurtRadii(levelOverseer);
    private readonly LeavingLight _leavingLight = new(levelOverseer, paths);
    private readonly GoingStraight _goingStraight = new(levelOverseer, paths);
    // 1 or -1 for which way round.
    private int _side = random.Next(2) * 2 - 1;
    private Vector2? _walkedFrom;
    private float _secondsHeldUp;
    private Errand? _approach;
    private float _secondsUntilLook;

    /// <summary>Whether it goes to the Raider right now, who is further away than it needs to be, instead of round them.</summary>
    public bool IsChasing { get; private set; }

    /// <summary>Whether it goes straight for the Raider or is right beside them, for want of any Darkness to circle in.</summary>
    public bool IsGoingStraight { get; private set; }

    /// <summary>The direction to walk in, or zero to wait. To be asked once every tick.</summary>
    public Vector2 WalkOn(ICharacter self, ICharacter raider, float seconds)
    {
        if (CountAndTellWhetherHeldUp(self, seconds))
        {
            _side = -_side;
        }

        IsChasing = false;
        _secondsUntilLook -= seconds;
        var heading = WalkInTheDark(self, raider, seconds) ?? WalkInTheOpen(self, raider, seconds);
        _walkedFrom = heading.IsZeroApprox() ? null : self.Centre;
        return heading;
    }

    /// <summary>Forgets where it was going, for when something else has moved it since.</summary>
    public void Interrupt()
    {
        _approach = null;
        _secondsUntilLook = 0;
        _walkedFrom = null;
        _leavingLight.Interrupt();
        StopGoingStraight();
    }

    // --- Helpers ---

    private bool CountAndTellWhetherHeldUp(ICharacter self, float seconds)
    {
        var isSlow = _walkedFrom is { } from
            && self.Centre.DistanceTo(from) < Tiles.ToPixels(HeldUpTilesPerSecond) * seconds;
        _secondsHeldUp = isSlow ? _secondsHeldUp + seconds : 0;
        if (_secondsHeldUp <= HeldUpSeconds)
        {
            return false;
        }

        _secondsHeldUp = 0;
        return true;
    }

    /// <summary>Nothing if it stands in Light without a way out.</summary>
    private Vector2? WalkInTheDark(ICharacter self, ICharacter raider, float seconds)
    {
        // A sliver of Shadow that it crosses while going straight for them is no place to stay.
        var isLit = _light.Contains(self.Centre) || (IsGoingStraight && paths.IsInOrNearLight(self.Centre));
        if (isLit && _approach is null)
        {
            // Somewhere it still sees the Raider, or it would come right back into the Light to look for them.
            return _leavingLight.WalkOn(self, seconds, spot => levelOverseer.IsClear(raider.Centre, spot));
        }

        _leavingLight.Interrupt();
        StopGoingStraight();
        return GoRound(new Round(self, raider, _light), seconds);
    }

    private Vector2 WalkInTheOpen(ICharacter self, ICharacter raider, float seconds)
    {
        if (_goingStraight.WalkOn(self, raider, seconds) is { } towards)
        {
            IsGoingStraight = IsChasing = true;
            return towards;
        }

        StopGoingStraight();
        return GoRound(new Round(self, raider, _hurtRadii), seconds);
    }

    private void StopGoingStraight()
    {
        IsGoingStraight = false;
        _goingStraight.Interrupt();
    }

    private Vector2 GoRound(Round round, float seconds)
    {
        if (_secondsUntilLook <= 0)
        {
            _secondsUntilLook = SecondsBetweenLooks;
            _approach = FindApproach(round);
        }

        if (_approach?.WalkOn(round.Self, seconds) is { } approaching)
        {
            IsChasing = true;
            return approaching;
        }

        _approach = null;
        return round.Self.Centre.DirectionTo(NextSpot(round));
    }

    /// <summary>To where it could circle on this side of the Raider, unless it is there already or can just go straight.</summary>
    private Errand? FindApproach(Round round)
    {
        var self = round.Self.Centre;
        if (round.DistanceInTiles <= ClosestInTiles + FarInTiles
            || FirstSpotAlong(round, round.FromRaider.Normalized(), ClosestInTiles) is not { } spot
            || round.DistanceInTiles - spot.DistanceTo(round.Raider.Centre) / Tiles.PixelsPerTile <= FarInTiles
            || !CouldGoOnFrom(spot, round, _side)
            || (paths.IsOpen(self, spot) && !round.OffLimits.IsOnTheWay(self, spot)))
        {
            return null;
        }

        // Keeps the path it has while the Raider hardly moves.
        var isSame = _approach is not null && _approach.Goal.DistanceTo(spot) <= Tiles.ToPixels(FarInTiles);
        var errand = isSame ? _approach! : new Errand(paths, spot, round.OffLimits.LightCost);
        return errand.PathFor(round.Self).GetsThere ? errand : null;
    }

    /// <summary>Its own spot means to wait there.</summary>
    private Vector2 NextSpot(Round round)
    {
        var self = round.Self.Centre;
        var tilesTooFar = round.DistanceInTiles - ClosestInTiles;
        var closer = self.MoveToward(round.Raider.Centre, Tiles.ToPixels(Mathf.Min(tilesTooFar, StraightCloserInTiles)));
        if (tilesTooFar > TooFarByInTiles
            && !round.OffLimits.IsOnTheWay(self, closer)
            && paths.IsOpen(self, closer)
            && CouldGoOnFrom(closer, round, _side))
        {
            IsChasing = true;
            return closer;
        }

        if (SpotFurtherRound(round, _side) is { } ahead)
        {
            return ahead;
        }

        if (SpotFurtherRound(round, -_side) is { } back)
        {
            _side = -_side;
            return back;
        }

        return self;
    }

    private static bool CouldGoOnFrom(Vector2 spot, Round round, int side)
    {
        var fromRaider = spot - round.Raider.Centre;
        var steps = Mathf.CeilToInt(ThinShadowInTiles / LeadInTiles);
        var turn = side * Tiles.ToPixels(LeadInTiles) / fromRaider.Length();
        return !Enumerable.Range(0, steps + 1)
            .Any(step => round.OffLimits.Contains(round.Raider.Centre + fromRaider.Rotated(turn * step)));
    }

    private Vector2? SpotFurtherRound(Round round, int side)
    {
        var distance = Mathf.Max(round.DistanceInTiles, ClosestInTiles);
        var direction = round.FromRaider.Normalized().Rotated(side * LeadInTiles / distance);
        var closer = Mathf.Max(distance - CloserInTiles, ClosestInTiles);
        var mayComeCloser = CouldGoOnFrom(round.Raider.Centre + direction * Tiles.ToPixels(closer), round, side);
        var spot = FirstSpotAlong(round, direction, mayComeCloser ? closer : Mathf.Min(distance, FurthestInTiles(round)));
        return spot is not null && !round.OffLimits.IsOnTheWay(round.Self.Centre, spot.Value) ? spot : null;
    }

    /// <summary>The first spot this way from the Raider that is not off limits, unless a wall comes first.</summary>
    private Vector2? FirstSpotAlong(Round round, Vector2 direction, float fromTiles)
    {
        var raider = round.Raider.Centre;
        return round.OffLimits.FirstOutside(raider, direction, fromTiles, FurthestInTiles(round)) is { } tiles
            && levelOverseer.IsClear(raider, raider + direction * Tiles.ToPixels(tiles + RoomForItsBodyInTiles))
                ? raider + direction * Tiles.ToPixels(tiles)
                : null;
    }

    // Further away than this, it would lose track of a Raider in Darkness.
    private float FurthestInTiles(Round round) => levelOverseer.IsInLastingLight(round.Raider.Centre)
        ? Mathf.Max(LooksWithinInTiles, round.DistanceInTiles + FurtherOutInTiles)
        : ClosestInTiles;

    /// <summary>
    /// Tells which Enemy goes around which Raider at this moment, and which areas the Enemy must not go into.
    /// </summary>
    private readonly record struct Round(ICharacter Self, ICharacter Raider, OffLimits OffLimits)
    {
        public Vector2 FromRaider => Self.Centre - Raider.Centre;

        public float DistanceInTiles => FromRaider.Length() / Tiles.PixelsPerTile;
    }
}
