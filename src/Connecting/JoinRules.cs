using System.Text;

namespace Raidiance.Connecting;

/// <summary>
/// Decides whether the Host lets a player join the Party, and says why not if the answer is no.
/// </summary>
/// <remarks>
/// <para><see cref="PartyConnection"/> asks it before a player counts as joined. The Host refuses a player with another
/// version of the game. The Host also refuses a player from the menu while a Raid runs, starts or ends, which
/// <see cref="RaidPhase"/> tells.</para>
/// <para>A player who joins with a launch option may enter a Raid that a launch option started. Those Raids start
/// without a Lobby, and the test sessions of the game depend on this. No one can enter a Raid that has a
/// <see cref="RaidResult"/>. If the Party is in the Lobby, a player with a launch option joins it there.</para>
/// </remarks>
public static class JoinRules
{
    public const string WrongVersion = "Your version does not match the host's";
    public const string RaidStarting = "A Raid is starting, try again when it is over";
    public const string RaidStillEnding = "The last Raid is still ending, try again in a moment";
    public const string RaidRunning = "A Raid is running, try again when it is over";

    /// <summary>What the Host knows about its own game.</summary>
    public sealed record Host(string Version, bool SkipsLobby, RaidPhase Raid);

    /// <summary>What a player says about themselves when they connect.</summary>
    public sealed record Joiner(string Version, bool SkipsLobby)
    {
        private const char Separator = '\n';

        public byte[] ToBytes() => Encoding.UTF8.GetBytes($"{(SkipsLobby ? "launch" : "menu")}{Separator}{Version}");

        /// <summary>Nothing if the bytes are not from a player of this game.</summary>
        public static Joiner? Read(byte[] bytes)
        {
            return Encoding.UTF8.GetString(bytes).Split(Separator, 2) switch
            {
                ["launch", var version] => new Joiner(version, SkipsLobby: true),
                ["menu", var version] => new Joiner(version, SkipsLobby: false),
                _ => null,
            };
        }
    }

    /// <summary>What the Host answers: the reason to refuse the player, or nothing if the player may join.</summary>
    public sealed record Answer(string? ReasonToRefuse)
    {
        private const char Separator = '\n';

        public byte[] ToBytes() =>
            Encoding.UTF8.GetBytes(ReasonToRefuse is null ? "welcome" : $"refused{Separator}{ReasonToRefuse}");

        /// <summary>Nothing if the bytes are not from a Host of this game.</summary>
        public static Answer? Read(byte[] bytes)
        {
            return Encoding.UTF8.GetString(bytes).Split(Separator, 2) switch
            {
                ["welcome"] => new Answer(ReasonToRefuse: null),
                ["refused", var reason] => new Answer(reason),
                _ => null,
            };
        }
    }

    /// <summary>The reason to tell the player, or nothing if the player may join.</summary>
    public static string? ReasonToRefuse(Host host, Joiner joiner)
    {
        if (joiner.Version != host.Version)
        {
            return WrongVersion;
        }

        return host.Raid switch
        {
            RaidPhase.None => null,
            RaidPhase.Running => joiner.SkipsLobby && host.SkipsLobby ? null : RaidRunning,
            RaidPhase.Decided or RaidPhase.Ending => RaidStillEnding,
            _ => RaidStarting,
        };
    }
}
