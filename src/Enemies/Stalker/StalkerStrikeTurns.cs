using System.Collections.Generic;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Makes sure that only one Stalker at a time attacks a Raider. The other Stalkers must wait for their turn.
/// </summary>
/// <remarks>
/// <see cref="GameHost"/> makes one object of this class for all Stalkers, and <see cref="StalkerStrike"/> asks it for a turn.
/// To change or remove this rule, change only this class.
/// </remarks>
/// <param name="isOneAtATime">Without it, anyone may attack whenever they like.</param>
public sealed class StalkerStrikeTurns(bool isOneAtATime = true)
{
    private readonly Dictionary<ICharacter, object> _attackers = new(ReferenceEqualityComparer.Instance);

    /// <summary>Whether someone else is attacking the Raider and the attacker has to wait.</summary>
    public bool IsTakenFromBy(ICharacter raider, object attacker) =>
        isOneAtATime && _attackers.TryGetValue(raider, out var holder) && holder != attacker;

    /// <summary>To be called when the attacker starts to wind up, which it may not while someone else has the turn.</summary>
    public void Take(ICharacter raider, object attacker) => _attackers[raider] = attacker;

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
