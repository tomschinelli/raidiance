using Godot;

namespace Raidiance.Raiders;

public static class CameraZoom
{
    private const float WindowHeightPerStep = 540;

    /// <summary>How many screen pixels each art pixel covers along one side.</summary>
    public static int For(Vector2I windowSize) =>
        Mathf.Max(1, Mathf.RoundToInt(windowSize.Y / WindowHeightPerStep));
}
