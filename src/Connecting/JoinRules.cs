using System;
using System.Text;

namespace Raidiance.Connecting;

/// <summary>
/// Decides whether the Host lets a player join the Party, and says why not if the answer is no.
/// </summary>
/// <remarks>
/// <para><see cref="Party"/> asks it when a player connects, before the player counts as joined. A player is refused
/// when the version of the game is not the same, or when a Raid is running and the player comes from the menu.</para>
/// <para>A player who joins with a launch option may enter a Raid that a launch option started. Those Raids have no
/// Lobby, and the test sessions of the game depend on this.</para>
/// </remarks>
public static class JoinRules
{
    public const string WrongVersion = "Your version does not match the host's";
    public const string RaidRunning = "A Raid is running, try again when it is over";

    /// <summary>What the Host knows about its own game.</summary>
    public sealed record Host(string Version, bool SkipsLobby, bool RaidRunning);

    /// <summary>What a player says about themselves when they connect.</summary>
    public sealed record Joiner(string Version, bool SkipsLobby)
    {
        private const char Separator = '\n';

        public byte[] ToBytes() => Encoding.UTF8.GetBytes($"{(SkipsLobby ? "launch" : "menu")}{Separator}{Version}");

        /// <summary>Nothing if the bytes are not from a player of this game.</summary>
        public static Joiner? Read(byte[] bytes)
        {
            string[] parts;
            try
            {
                parts = Encoding.UTF8.GetString(bytes).Split(Separator, 2);
            }
            catch (ArgumentException)
            {
                return null;
            }

            return parts switch
            {
                ["launch", var version] => new Joiner(version, SkipsLobby: true),
                ["menu", var version] => new Joiner(version, SkipsLobby: false),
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

        var mayEnterRunningRaid = joiner.SkipsLobby && host.SkipsLobby;
        return host.RaidRunning && !mayEnterRunningRaid ? RaidRunning : null;
    }
}
