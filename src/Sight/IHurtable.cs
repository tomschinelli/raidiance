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

    /// <summary>
    /// For the host only: hurts each one that has health by as much as the rules say, if at all.
    /// Given the Raider who shot, it is by a Shot.
    /// </summary>
    static void HurtEach(IEnumerable<ICharacter> characters, Func<ICharacter, float> hurtTo, ICharacter? shooter = null)
    {
        foreach (var character in characters)
        {
            if (character is IHurtable hurtable && hurtTo(character) is > 0 and var hurt)
            {
                if (shooter is null)
                {
                    hurtable.Hurt(hurt);
                }
                else
                {
                    hurtable.HurtByShot(hurt, shooter);
                }
            }
        }
    }
}
