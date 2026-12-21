using System;
using Godot;
using Raidiance.Levels;

namespace Raidiance.Enemies;

public static class RandomSpots
{
    // The root spreads the spots evenly instead of crowding them in the middle.
    public static Vector2 SpotAround(this Random random, Vector2 centre, float radiusInTiles) =>
        centre + Vector2.FromAngle(random.NextSingle() * Mathf.Tau) * Tiles.ToPixels(radiusInTiles) * Mathf.Sqrt(random.NextSingle());
}
