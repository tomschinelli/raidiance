using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Calculates the zoom of the camera from the height of the window. The zoom is always a full number, so that the pixel
/// art stays sharp.
/// </summary>
/// <remarks>
/// <see cref="RaiderPlayerController"/> applies the zoom to its camera.
/// </remarks>
public static class CameraZoom
{
    private const float WindowHeightPerStep = 540;

    /// <summary>How many screen pixels each art pixel covers along one side.</summary>
    public static int For(Vector2I windowSize) =>
        Mathf.Max(1, Mathf.RoundToInt(windowSize.Y / WindowHeightPerStep));
}
