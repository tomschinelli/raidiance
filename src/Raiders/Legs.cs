using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// Calculates in which direction the legs of a Raider point, and if they walk or stand.
/// </summary>
/// <remarks>
/// The legs follow the movement, but the upper body follows the aim. Thus, a Raider can walk in one direction and aim
/// in a different one.
/// </remarks>
public static class Legs
{
    // What is left of the speed while a wall is in the way.
    private const float StoppedInTilesPerSecond = 0.1f;

    /// <summary>In radians.</summary>
    public static float Direction(Vector2 velocity, float aim) => IsWalking(velocity) ? velocity.Angle() : aim;

    public static bool IsWalking(Vector2 velocity) =>
        velocity.Length() > Tiles.ToPixels(StoppedInTilesPerSecond);
}
