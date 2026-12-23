using System;

namespace Raidiance;

/// <summary>
/// How a Raid ended: the Party won or lost. A Raid that the Host ends early has no Raid Result.
/// </summary>
/// <remarks>
/// <see cref="RaidEnding"/> decides it. <see cref="RaidResultNotice"/> shows it over the Level, and
/// <see cref="Menus.Lobby"/> shows it after the Raid.
/// </remarks>
public enum RaidResult
{
    BossDefeated,
    PartyWipedOut,
}

/// <summary>
/// Gives the words that the players read for a <see cref="RaidResult"/>.
/// </summary>
public static class RaidResultWords
{
    public static string InWords(this RaidResult result) => result switch
    {
        RaidResult.BossDefeated => "Boss defeated",
        RaidResult.PartyWipedOut => "Party wiped out",
        _ => throw new ArgumentOutOfRangeException(nameof(result)),
    };
}
