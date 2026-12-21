namespace Raidiance.Enemies;

/// <summary>How much of a circle shows around a hurt Enemy: all of it at full health shrinking to nothing as health runs out.</summary>
public static class HealthArc
{
    public static bool IsShown(float healthLeft, float max) => healthLeft > 0 && healthLeft < max;

    /// <returns>The length of the arc in radians.</returns>
    public static double Sweep(float healthLeft, float max) => 2 * System.Math.PI * healthLeft / max;
}
