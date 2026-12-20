using Godot;
using Raidiance.Levels;

namespace Raidiance.Raiders;

/// <summary>Legs often point another way than the upper body, which always follows the aim.</summary>
public static class Legs
{
    // What is left of the speed while a wall is in the way.
    private const float StoppedInTilesPerSecond = 0.1f;

    /// <summary>In radians.</summary>
    public static float Direction(Vector2 velocity, float aim) => IsWalking(velocity) ? velocity.Angle() : aim;

    public static bool IsWalking(Vector2 velocity) =>
        velocity.Length() > Tiles.ToPixels(StoppedInTilesPerSecond);
}
