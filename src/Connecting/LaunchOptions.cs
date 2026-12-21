using System;

namespace Raidiance.Connecting;

/// <summary>
/// Tells <see cref="Game"/> how to start: host a Raid or join one. It reads this from the text after <c>--</c> on the
/// command line.
/// </summary>
public abstract record LaunchOptions
{
    public const string Usage = "use --host, or --join <address>";

    /// <summary>
    /// The player hosts the Raid. This is also how you play alone.
    /// </summary>
    public sealed record Host : LaunchOptions;

    /// <summary>
    /// The player joins the Raid of a Host at this network address.
    /// </summary>
    public sealed record Join(string Address) : LaunchOptions;

    /// <summary>
    /// The command line is not correct. The game shows the reason and then stops.
    /// </summary>
    public sealed record Invalid(string Reason) : LaunchOptions;

    // There is no menu yet, so starting without options hosts, which is also how one plays alone.
    public static LaunchOptions Parse(string[] arguments) => arguments switch
    {
        [] or ["--host"] => new Host(),
        ["--join", var address] when !address.StartsWith('-') => new Join(address),
        _ => new Invalid($"Cannot start with \"{string.Join(' ', arguments)}\": {Usage}"),
    };
}
