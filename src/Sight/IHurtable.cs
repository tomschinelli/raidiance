using System;
using System.Collections.Generic;

namespace Raidiance.Sight;

/// <summary>A character with health that Light can take away.</summary>
public interface IHurtable
{
    /// <summary>For the host only, which then tells everyone.</summary>
    void Hurt(float amount);

    /// <summary>For the host only: hurts each one that has health by as much as the rules say, if at all.</summary>
    static void HurtEach(IEnumerable<ICharacter> characters, Func<ICharacter, float> hurtTo)
    {
        foreach (var character in characters)
        {
            if (character is IHurtable hurtable && hurtTo(character) is > 0 and var hurt)
            {
                hurtable.Hurt(hurt);
            }
        }
    }
}
