namespace Raidiance.Connecting;

/// <summary>
/// Where the Party of a Host is between two Raids. Others can join only in the phase <see cref="None"/>.
/// </summary>
/// <remarks>
/// <para><see cref="PartyConnection"/> changes it on the computer of the Host, and <see cref="JoinRules"/> uses it to
/// refuse players.</para>
/// <para>A Raid does not start or end for all players in the same moment, because the Host waits for slow ones. Thus,
/// there are phases between the Lobby and the Raid.</para>
/// </remarks>
public enum RaidPhase
{
    /// <summary>The Party is in the Lobby, and nothing of an earlier Raid remains.</summary>
    None,

    /// <summary>The Host chose to start the Raid, but a player is joining at that moment.</summary>
    Starting,

    Running,

    /// <summary>The Raid has a <see cref="RaidResult"/>, and everyone sees it before the Party goes back to the Lobby.</summary>
    Decided,

    /// <summary>The Party is back in the Lobby, but messages about the old Raid can still come.</summary>
    Ending,

    /// <summary>The same as <see cref="Ending"/>, and the Host already chose to start the next Raid.</summary>
    EndingBeforeNext,
}
