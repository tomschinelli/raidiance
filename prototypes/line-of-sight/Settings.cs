// PROTOTYPE, throwaway. All the values to tweak; change one and run again.
using Godot;

public static class Settings
{
    // Twilight: the ambient light everywhere, Shadow included. Black = none at all.
    public static readonly Color Twilight = new(0.04f, 0.0425f, 0.06f);
    // Z steps through these multiples of it while playing.
    public static readonly float[] TwilightSteps = { 1f, 2f, 4f, 0f, 0.5f };

    // Outside your Line of Sight.
    public const float OutsideBrightness = 0.5f; // 0 = black
    public const float OutsideGlow = 0.18f;      // how much of a lit area still glows

    // Your field of view. V, F, X and C step through or toggle these.
    public static readonly float[] FovDegrees = { 90, 60, 360, 160, 120 };
    public static readonly float[] SideFades = { 0.6f, 0.08f, 0.3f }; // radians
    public const float DistanceFadeEnd = 620;
    public const float CloseCircle = 100;
    public const bool StartWithDistanceFade = false;
    public const bool StartWithCloseCircle = false;

    // Enemies' field of view.
    public const float EnemyFovDegrees = 120;
    public const float EnemyMarkerLength = 160; // only how long the drawn cone is
}
