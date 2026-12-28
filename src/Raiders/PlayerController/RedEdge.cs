using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Calculates how red each edge of the screen is. After a Strike, the edge on the side of the attacker flashes the
/// most. In the last third of the Health, all edges stay a little red.
/// </summary>
/// <remarks>
/// <see cref="HealthHud"/> draws the edges. It adds the red to the picture and does not make the picture darker. Thus,
/// the edge does not look like Darkness.
/// </remarks>
public sealed class RedEdge
{
    public const float FlashSeconds = 0.7f;

    private const float FlashAtTheStrikeSide = 0.7f;
    private const float FlashAtTheOppositeSide = 0.15f;
    private const float Glow = 0.18f;
    private const float LastThird = 1f / RaiderHealth.StrikesToEmpty + 0.001f;

    public static readonly Vector2[] Sides = [Vector2.Left, Vector2.Right, Vector2.Up, Vector2.Down];

    private Vector2 _towards;
    private float _secondsLeft;

    /// <param name="towards">Where the Strike came from, as seen from the Raider.</param>
    public void Flash(Vector2 towards)
    {
        _towards = towards.Normalized();
        _secondsLeft = FlashSeconds;
    }

    public void Tick(float seconds) => _secondsLeft = Mathf.Max(0, _secondsLeft - seconds);

    /// <param name="side">Which edge, as the direction from the middle of the screen to it.</param>
    /// <returns>From 0 to 1.</returns>
    public float Strength(Vector2 side, float healthFraction)
    {
        var facing = (side.Dot(_towards) + 1) / 2;
        var flash = _secondsLeft / FlashSeconds * Mathf.Lerp(FlashAtTheOppositeSide, FlashAtTheStrikeSide, facing);
        var glow = healthFraction <= LastThird ? Glow : 0;
        return Mathf.Clamp(flash + glow, 0, 1);
    }
}
