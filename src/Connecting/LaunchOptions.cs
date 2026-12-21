using System;

namespace Raidiance.Connecting;

/// <summary>
/// Tells <see cref="Main"/> how to start: show the menu, host a Raid or join one. It reads this from the text after
/// <c>--</c> on the command line.
/// </summary>
public abstract record LaunchOptions
{
    public const string Usage = "use --host, or --join <address>, or nothing for the menu";

    /// <summary>
    /// There are no options. The player chooses in the main menu.
    /// </summary>
    public sealed record Menu : LaunchOptions;

    /// <summary>
    /// The player hosts, and the Raid starts immediately. Others can join it while it runs.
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

    public static LaunchOptions Parse(string[] arguments) => arguments switch
    {
        [] => new Menu(),
        ["--host"] => new Host(),
        ["--join", var address] when !address.StartsWith('-') => new Join(address),
        _ => new Invalid($"Cannot start with \"{string.Join(' ', arguments)}\": {Usage}"),
    };
}
