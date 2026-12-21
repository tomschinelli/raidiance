using Godot;

namespace Raidiance.Weapons;

/// <summary>
/// Controls the fire rate of a <see cref="Gun"/>. It fires immediately when the player pulls the trigger, and then at a
/// constant rate.
/// </summary>
public sealed class Trigger(float shotsPerSecond)
{
    // Sums of ticks are never exact, and a shot must not slip to the tick after.
    private const float Tolerance = 1e-4f;

    private float _secondsUntilReady;

    /// <summary>Called once every physics tick, with how long the tick lasted.</summary>
    public bool Fires(bool held, float seconds)
    {
        var fires = held && _secondsUntilReady <= Tolerance;
        if (fires)
        {
            // Any time it was ready too long counts towards the next shot, so the rate does not depend on the tick.
            _secondsUntilReady += 1 / shotsPerSecond;
        }

        // A trigger let go saves up nothing.
        _secondsUntilReady = Mathf.Max(_secondsUntilReady - seconds, held ? -seconds : 0);
        return fires;
    }
}
