using Godot;
using Raidiance.Levels;

namespace Raidiance.Raiders;

/// <summary>
/// Makes the movement of characters look smooth. The messages of the Host do not come at regular times. Without this
/// class, the characters jump.
/// </summary>
/// <remarks>
/// <see cref="Raider"/> and <see cref="Enemies.Enemy"/> use it to move the visible figure to the last position from the
/// Host.
/// </remarks>
public static class Smoothing
{
    // Higher follows the host more closely but shows more of the unevenness.
    private const float CatchUpPerSecond = 20;
    private const float JumpInTiles = 3;

    public static Vector2 Position(Vector2 shown, Vector2 target, float seconds) =>
        shown.DistanceTo(target) > Tiles.ToPixels(JumpInTiles)
            ? target
            : shown.Lerp(target, CaughtUpAfter(seconds));

    public static float Angle(float shown, float target, float seconds) =>
        Mathf.LerpAngle(shown, target, CaughtUpAfter(seconds));

    private static float CaughtUpAfter(float seconds) => 1 - Mathf.Exp(-CatchUpPerSecond * seconds);
}
