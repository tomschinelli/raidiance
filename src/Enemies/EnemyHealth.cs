using Godot;

namespace Raidiance.Enemies;

/// <summary>What is left of an Enemy's health. It never comes back, and once it has run out the Enemy stays dead.</summary>
public sealed class EnemyHealth(float left)
{
    public float Current { get; private set; } = left;

    public bool IsDead => Current <= 0;

    /// <returns>Whether it took any harm.</returns>
    public bool Hurt(float amount)
    {
        if (amount <= 0 || IsDead)
        {
            return false;
        }

        Current = Mathf.Max(0, Current - amount);
        return true;
    }
}
