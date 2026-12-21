using System.Collections.Generic;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Who may wind up or lunge at a Raider right now: if Enemies take turns, only one at a time per Raider. Shared by all
/// Enemies of a Game; the one place to change or remove the rule.
/// </summary>
/// <param name="isOneAtATime">Without it, anyone may attack whenever they like.</param>
public sealed class StrikeTurns(bool isOneAtATime = true)
{
    private readonly Dictionary<ICharacter, object> _attackers = new(ReferenceEqualityComparer.Instance);

    /// <summary>Whether someone else is attacking the Raider and the attacker has to wait.</summary>
    public bool IsTakenFromBy(ICharacter raider, object attacker) =>
        isOneAtATime && _attackers.TryGetValue(raider, out var holder) && holder != attacker;

    /// <summary>Whether the attacker now has the turn on the Raider, which is not so if someone else has it.</summary>
    public bool TryTake(ICharacter raider, object attacker)
    {
        if (IsTakenFromBy(raider, attacker))
        {
            return false;
        }

        _attackers[raider] = attacker;
        return true;
    }

    /// <summary>To be called when the attacker is done, interrupted, dead or gone.</summary>
    public void Release(object attacker)
    {
        foreach (var (raider, holder) in _attackers)
        {
            if (holder == attacker)
            {
                _attackers.Remove(raider);
                return;
            }
        }
    }
}
