using System;
using System.Collections.Generic;

namespace Raidiance.Sight;

/// <summary>
/// A character that Light can hurt, such as a <see cref="Enemies.Stalker"/>. A class must implement this interface to
/// get damage from Light.
/// </summary>
/// <remarks>
/// <see cref="SteadyHurt"/> gives the damage of Light Sources, and <see cref="Weapons.Gun"/> gives the damage of Shots.
/// A Raider does not implement it, because Light never hurts a Raider.
/// </remarks>
public interface IHurtable
{
    /// <summary>For the host only, which then tells everyone.</summary>
    void Hurt(float amount);

    /// <summary>For the host only: hurt by a Shot of this Raider, which Enemies may react to more than to Light.</summary>
    void HurtByShot(float amount, ICharacter shooter) => Hurt(amount);

    /// <summary>Each one that has health and is hurt at all, with by how much the rules say.</summary>
    static IEnumerable<(IHurtable Hurtable, float Amount)> HurtAmong(IEnumerable<ICharacter> characters, Func<ICharacter, float> hurtTo)
    {
        foreach (var character in characters)
        {
            if (character is IHurtable hurtable && hurtTo(character) is > 0 and var amount)
            {
                yield return (hurtable, amount);
            }
        }
    }
}
