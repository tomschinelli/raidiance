using System;
using System.Linq;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// An area that an Enemy must not go into, such as all Light or only each Hurt Radius. It also finds the edge of that
/// area.
/// </summary>
/// <remarks>
/// <see cref="StalkerCircle"/> uses it to stay immediately outside the Light. <see cref="GoingStraight"/> and
/// <see cref="StalkerStrike"/> use it to stay out of each Hurt Radius.
/// </remarks>
/// <param name="lightCost">As for <see cref="Paths.Find"/>, for a path that keeps out of it too.</param>
internal sealed class OffLimits(Predicate<Vector2> contains, float lightCost)
{
    private const float OutsideTheEdgeInTiles = 0.5f;
    private const float StepInTiles = 0.25f;

    /// <summary>The Hurt Radii, for one that does not mind Light that only reveals.</summary>
    public static OffLimits HurtRadii(LevelOverseer levelOverseer) => new(spot => levelOverseer.HurtAt(spot) > 0, lightCost: 1);

    public float LightCost => lightCost;

    public bool Contains(Vector2 spot) => contains(spot);

    /// <summary>Whether a straight line gets into it.</summary>
    public bool IsOnTheWay(Vector2 from, Vector2 to)
    {
        var steps = Mathf.CeilToInt(from.DistanceTo(to) / Tiles.ToPixels(StepInTiles));
        return Enumerable.Range(1, steps).Any(step => Contains(from.Lerp(to, (float)step / steps)));
    }

    /// <summary>How many tiles from the centre, going this way, one is first outside and not right at the edge.</summary>
    public float? FirstOutside(Vector2 centre, Vector2 direction, float fromTiles, float furthestInTiles)
    {
        bool IsOutside(float tiles) => !Contains(centre + direction * Tiles.ToPixels(tiles));

        if (IsOutside(fromTiles) && (fromTiles >= furthestInTiles || IsOutside(fromTiles - OutsideTheEdgeInTiles)))
        {
            return fromTiles;
        }

        for (var inside = fromTiles - OutsideTheEdgeInTiles; inside < furthestInTiles; inside += StepInTiles)
        {
            if (IsOutside(inside) || !IsOutside(inside + StepInTiles))
            {
                continue;
            }

            var spot = Mathf.Max(EdgeBetween(IsOutside, inside, inside + StepInTiles) + OutsideTheEdgeInTiles, fromTiles);
            if (spot <= furthestInTiles && IsOutside(spot))
            {
                return spot;
            }
        }

        return null;
    }

    // Exact, because an edge that jumps back and forth by a step would make it zigzag.
    private static float EdgeBetween(Predicate<float> isOutside, float inside, float outside)
    {
        while (outside - inside > 0.01f)
        {
            var middle = (inside + outside) / 2;
            (inside, outside) = isOutside(middle) ? (inside, middle) : (middle, outside);
        }

        return outside;
    }
}
