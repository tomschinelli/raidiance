using System.Collections.Generic;
using Raidiance.Sight;

namespace Raidiance.Raiders;

/// <summary>
/// Notices when the Party is wiped out: every Raider who is still in the Raid is Downed.
/// </summary>
/// <remarks>
/// <para><see cref="Game"/> has one, only on the computer of the Host, and asks it in every tick.</para>
/// <para>It looks at the Raiders, and not at single events. Thus, it also notices a wipe when the last standing Raider
/// leaves. A Raid without Raiders is not a wipe.</para>
/// </remarks>
public sealed class PartyWipe
{
    private bool _isWipedOut;

    /// <returns>
    /// Whether the Party is wiped out just now. It is true one time for each wipe. A standing Raider who joins ends
    /// the wipe.
    /// </returns>
    public bool IsNoticedNow(IReadOnlyList<ICharacter> party)
    {
        var wasWipedOut = _isWipedOut;
        _isWipedOut = IsWipedOut(party);
        return _isWipedOut && !wasWipedOut;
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
