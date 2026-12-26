using Godot;

namespace Raidiance.Enemies;

/// <summary>
/// Counts the Health of an Enemy. This Health never comes back. When it is empty, the Enemy is dead permanently.
/// </summary>
/// <remarks>
/// <see cref="StalkerHost"/> uses this class. For the Health of a Raider, which comes back, see
/// <see cref="Raiders.RaiderHealth"/>.
/// </remarks>
public sealed class EnemyHealth(float left)
{
    public float Current { get; private set; } = left;

    public bool IsDead => Current <= 0;

    /// <returns>Whether it was still alive to be hurt.</returns>
    public bool Hurt(float amount)
    {
        if (IsDead)
        {
            return false;
        }

        Current = Mathf.Max(0, Current - amount);
        return true;
    }
}
