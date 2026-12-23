using System.Collections.Generic;
using Raidiance.Sight;

namespace Raidiance;

/// <summary>
/// Decides when and how a Raid ends. The Party wins when the Boss is defeated. The Party loses when it is wiped out:
/// every Raider who is still in the Raid is Downed.
/// </summary>
/// <remarks>
/// <para><see cref="Game"/> has one for each Raid, only on the computer of the Host, and asks it in every tick. Thus, the
/// time of one Raid can never end the next Raid.</para>
/// <para>The first <see cref="RaidResult"/> stands. If a win and a wipe come in the same tick, it is a win.</para>
/// <para>It looks at the Raiders, and not at single events. Thus, it also notices a wipe when the last standing Raider
/// leaves. A Raid without Raiders is not a wipe.</para>
/// </remarks>
public sealed class RaidEnding
{
    /// <summary>How long everyone sees the result before the Party goes back to the Lobby.</summary>
    private const float SecondsShown = 5;

    private bool _isBossDefeated;
    private float _secondsSinceResult;

    /// <summary>Nothing while the Raid goes on.</summary>
    public RaidResult? Result { get; private set; }

    /// <summary>Whether everyone has seen the result, so that the Party can go back to the Lobby.</summary>
    public bool IsOver => _secondsSinceResult >= SecondsShown;

    /// <summary>It counts in the next tick, together with who was Downed until then.</summary>
    public void DefeatBoss() => _isBossDefeated = true;

    public void Tick(IReadOnlyList<ICharacter> party, float seconds)
    {
        if (Result is not null)
        {
            _secondsSinceResult += seconds;
        }
        else if (_isBossDefeated)
        {
            Result = RaidResult.BossDefeated;
        }
        else if (IsWipedOut(party))
        {
            Result = RaidResult.PartyWipedOut;
        }
    }

    // Without LINQ, which would make work for the garbage collector in every tick.
    private static bool IsWipedOut(IReadOnlyList<ICharacter> party)
    {
        for (var index = 0; index < party.Count; index++)
        {
            if (!party[index].IsDowned)
            {
                return false;
            }
        }

        return party.Count > 0;
    }
}
