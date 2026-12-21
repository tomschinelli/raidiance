using System;
using System.Linq;
using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// How an Enemy goes round the Raider it noticed, from the dark: just outside the Light, or close by a Raider in
/// Darkness. Where the Light or a wall is in its way it turns back, so it may end up pacing or waiting in a dark corner.
/// From far away it first finds a path to where it can circle. Where there is no Darkness to go to,
/// it keeps just outside the Hurt Radii instead.
/// </summary>
public sealed class Circling(LevelOverseer levelOverseer, Paths paths, Random random)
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
    private const float OutsideTheEdgeInTiles = 0.5f;
    // How far ahead on its way round it picks the next spot, and how much closer that may be.
    private const float LeadInTiles = 0.5f;
    private const float CloserInTiles = 0.4f;
    private const float StraightCloserInTiles = 1;
    // Small enough to go after a Raider who walks away in Darkness before it no longer Senses them.
    private const float TooFarByInTiles = 0.1f;
    // Only comes closer where it could go on for this long, or it would dive into every thin Shadow it passes and be stuck.
    private const float ThinShadowInTiles = 2.5f;
    private const float RoomForItsBodyInTiles = 0.5f;
    private const float StepInTiles = 0.25f;
    // Slower than this for this long, something is in the way.
    private const float HeldUpTilesPerSecond = 0.5f;
    private const float HeldUpSeconds = 0.25f;
    // Further than this from where it could circle, it looks for a path there.
    private const float FarInTiles = 1;
    // Looking for the edge of the Light and a path there is too much work for every tick.
    private const float SecondsBetweenLooks = 0.5f;

    private readonly LeavingLight _leavingLight = new(levelOverseer, paths);
    // 1 or -1 for which way round.
    private int _side = random.Next(2) * 2 - 1;
    private Vector2? _walkedFrom;
    private float _secondsHeldUp;
    private Errand? _approach;
    private float _secondsUntilLook;

    /// <summary>Whether it goes to the Raider, who is further away than it needs to be, instead of round them.</summary>
    public bool IsClosingIn { get; private set; }

    /// <summary>The direction to walk in, or zero to wait. To be asked once every tick.</summary>
    public Vector2 Heading(ICharacter self, ICharacter raider, float seconds)
    {
        if (IsHeldUp(self, seconds))
        {
            _side = -_side;
        }

        IsClosingIn = false;
        _secondsUntilLook -= seconds;
        var heading = InTheDark(self, raider, seconds) ?? OutsideHurtRadii(self, raider, seconds);
        _walkedFrom = heading.IsZeroApprox() ? null : self.Centre;
        return heading;
    }

    private bool IsHeldUp(ICharacter self, float seconds)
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
    private Vector2? InTheDark(ICharacter self, ICharacter raider, float seconds)
    {
        if (levelOverseer.IsInLastingLight(self.Centre) && _approach is null)
        {
            // Somewhere it still sees the Raider, or it would come right back into the Light to look for them.
            return _leavingLight.Heading(self, seconds, spot => levelOverseer.IsClear(raider.Centre, spot));
        }

        _leavingLight.Interrupt();
        return Round(self, raider, Paths.ShunsLight, levelOverseer.IsInLastingLight, seconds);
    }

    private Vector2 OutsideHurtRadii(ICharacter self, ICharacter raider, float seconds) =>
        Round(self, raider, lightCost: 1, spot => levelOverseer.HurtAt(spot) > 0, seconds);

    private Vector2 Round(ICharacter self, ICharacter raider, float lightCost, Predicate<Vector2> avoid, float seconds)
    {
        if (_secondsUntilLook <= 0)
        {
            _secondsUntilLook = SecondsBetweenLooks;
            _approach = FindApproach(self, raider, lightCost, avoid);
        }

        if (_approach?.Heading(self, seconds) is { } approaching)
        {
            IsClosingIn = true;
            return approaching;
        }

        _approach = null;
        return self.Centre.DirectionTo(NextSpotRound(self, raider, avoid));
    }

    /// <summary>To where it could circle on this side of the Raider, unless it is there already or can just go straight.</summary>
    private Errand? FindApproach(ICharacter self, ICharacter raider, float lightCost, Predicate<Vector2> avoid)
    {
        var direction = raider.Centre.DirectionTo(self.Centre);
        if (self.Centre.DistanceTo(raider.Centre) <= Tiles.ToPixels(ClosestInTiles + FarInTiles)
            || FirstSpotAlong(self, raider, direction, ClosestInTiles, avoid) is not { } spot
            || self.Centre.DistanceTo(raider.Centre) - spot.DistanceTo(raider.Centre) <= Tiles.ToPixels(FarInTiles)
            || !CouldGoOnFrom(spot, raider, _side, avoid)
            || (paths.IsOpen(self.Centre, spot) && AvoidsAllTheWay(self.Centre, spot, avoid)))
        {
            return null;
        }

        // Keeps the path it has while the Raider hardly moves.
        var isSame = _approach is not null && _approach.Goal.DistanceTo(spot) <= Tiles.ToPixels(FarInTiles);
        var errand = isSame ? _approach! : new Errand(paths, spot, lightCost);
        return errand.PathFor(self).GetsThere ? errand : null;
    }

    /// <summary>Its own spot means to wait there.</summary>
    private Vector2 NextSpotRound(ICharacter self, ICharacter raider, Predicate<Vector2> avoid)
    {
        var tooFarBy = self.Centre.DistanceTo(raider.Centre) - Tiles.ToPixels(ClosestInTiles);
        var closer = self.Centre.MoveToward(raider.Centre, Mathf.Min(tooFarBy, Tiles.ToPixels(StraightCloserInTiles)));
        if (tooFarBy > Tiles.ToPixels(TooFarByInTiles)
            && AvoidsAllTheWay(self.Centre, closer, avoid)
            && paths.IsOpen(self.Centre, closer)
            && CouldGoOnFrom(closer, raider, _side, avoid))
        {
            IsClosingIn = true;
            return closer;
        }

        if (SpotFurtherRound(self, raider, _side, avoid) is { } ahead)
        {
            return ahead;
        }

        if (SpotFurtherRound(self, raider, -_side, avoid) is { } back)
        {
            _side = -_side;
            return back;
        }

        return self.Centre;
    }

    private static bool CouldGoOnFrom(Vector2 spot, ICharacter raider, int side, Predicate<Vector2> avoid)
    {
        var fromRaider = spot - raider.Centre;
        var steps = Mathf.CeilToInt(ThinShadowInTiles / LeadInTiles);
        var turn = side * Tiles.ToPixels(LeadInTiles) / fromRaider.Length();
        return Enumerable.Range(0, steps + 1).All(step => !avoid(raider.Centre + fromRaider.Rotated(turn * step)));
    }

    private Vector2? SpotFurtherRound(ICharacter self, ICharacter raider, int side, Predicate<Vector2> avoid)
    {
        var fromRaider = self.Centre - raider.Centre;
        var distance = Mathf.Max(fromRaider.Length() / Tiles.PixelsPerTile, ClosestInTiles);
        var direction = fromRaider.Normalized().Rotated(side * LeadInTiles / distance);
        var closer = Mathf.Max(distance - CloserInTiles, ClosestInTiles);
        var isOpen = CouldGoOnFrom(raider.Centre + direction * Tiles.ToPixels(closer), raider, side, avoid);
        var spot = FirstSpotAlong(self, raider, direction, isOpen ? closer : Mathf.Min(distance, FurthestFrom(self, raider)), avoid);
        return spot is not null && AvoidsAllTheWay(self.Centre, spot.Value, avoid) ? spot : null;
    }

    /// <summary>The first spot this way that is not right at the edge of what to avoid, unless a wall comes first.</summary>
    private Vector2? FirstSpotAlong(ICharacter self, ICharacter raider, Vector2 direction, float fromTiles, Predicate<Vector2> avoid)
    {
        Vector2 SpotAt(float tiles) => raider.Centre + direction * Tiles.ToPixels(tiles);
        bool Avoids(float tiles) => !avoid(SpotAt(tiles));

        if (FirstAvoiding(Avoids, fromTiles, FurthestFrom(self, raider)) is not { } first)
        {
            return null;
        }

        return levelOverseer.IsClear(raider.Centre, SpotAt(first + RoomForItsBodyInTiles)) ? SpotAt(first) : null;
    }

    // Further away than this, it would lose track of a Raider in Darkness.
    private float FurthestFrom(ICharacter self, ICharacter raider) => levelOverseer.IsInLastingLight(raider.Centre)
        ? Mathf.Max(LooksWithinInTiles, self.Centre.DistanceTo(raider.Centre) / Tiles.PixelsPerTile + FurtherOutInTiles)
        : ClosestInTiles;

    private static float? FirstAvoiding(Predicate<float> avoids, float from, float furthest)
    {
        if (avoids(from) && (from >= furthest || avoids(from - OutsideTheEdgeInTiles)))
        {
            return from;
        }

        for (var inside = from - OutsideTheEdgeInTiles; inside < furthest; inside += StepInTiles)
        {
            if (avoids(inside) || !avoids(inside + StepInTiles))
            {
                continue;
            }

            var outside = Mathf.Max(EdgeBetween(avoids, inside, inside + StepInTiles) + OutsideTheEdgeInTiles, from);
            if (outside <= furthest && avoids(outside))
            {
                return outside;
            }
        }

        return null;
    }

    // Exact, because an edge that jumps back and forth by a step would make it zigzag.
    private static float EdgeBetween(Predicate<float> avoids, float inside, float outside)
    {
        while (outside - inside > 0.01f)
        {
            var middle = (inside + outside) / 2;
            (inside, outside) = avoids(middle) ? (inside, middle) : (middle, outside);
        }

        return outside;
    }

    private static bool AvoidsAllTheWay(Vector2 from, Vector2 to, Predicate<Vector2> avoid)
    {
        var steps = Mathf.CeilToInt(from.DistanceTo(to) / Tiles.ToPixels(StepInTiles));
        return Enumerable.Range(1, steps).All(step => !avoid(from.Lerp(to, (float)step / steps)));
    }
}
