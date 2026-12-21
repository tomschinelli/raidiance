namespace Raidiance.Enemies;

/// <summary>
/// Calculates how much of the Health Circle to show around a hurt Enemy. The circle becomes shorter when the Health
/// decreases.
/// </summary>
/// <remarks>
/// <see cref="HealthCircle"/> draws the result.
/// </remarks>
public static class HealthArc
{
    public static bool IsShown(float healthLeft, float max) => healthLeft > 0 && healthLeft < max;

    /// <returns>The length of the arc in radians.</returns>
    public static double Sweep(float healthLeft, float max) => 2 * System.Math.PI * healthLeft / max;
}
