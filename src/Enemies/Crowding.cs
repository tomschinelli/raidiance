using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Levels;

namespace Raidiance.Enemies;

/// <summary>Enemies do not block each other, but those who come too close drift apart again.</summary>
public static class Crowding
{
    // Between the centres, so a little more than touching.
    private const float RoomInTiles = 1.25f;
    private const float MostTilesPerSecond = 2;

    /// <summary>The velocity to add, stronger the closer the others are.</summary>
    public static Vector2 PushApart(Vector2 centre, IEnumerable<Vector2> others) =>
        others.Aggregate(Vector2.Zero, (push, other) => push + PushFrom(centre, other))
            .LimitLength(Tiles.ToPixels(MostTilesPerSecond));

    private static Vector2 PushFrom(Vector2 centre, Vector2 other)
    {
        var closeness = 1 - centre.DistanceTo(other) / Tiles.ToPixels(RoomInTiles);
        return other.DirectionTo(centre) * Mathf.Max(closeness, 0) * Tiles.ToPixels(MostTilesPerSecond);
    }
}
