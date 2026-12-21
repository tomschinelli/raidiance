using System;
using System.Collections.Generic;

namespace Raidiance.Sight;

/// <summary>A character with health that Light can take away.</summary>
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
