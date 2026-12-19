using System;

namespace Raidiance.Connecting;

/// <summary>How the game was asked to start, from the arguments after <c>--</c> on its command line.</summary>
public abstract record LaunchOptions
{
    public const string Usage = "use --host, or --join <address>";

    public sealed record Host : LaunchOptions;

    public sealed record Join(string Address) : LaunchOptions;

    public sealed record Invalid(string Reason) : LaunchOptions;

    // There is no menu yet, so starting without options hosts, which is also how one plays alone.
    public static LaunchOptions Parse(string[] arguments) => arguments switch
    {
        [] or ["--host"] => new Host(),
        ["--join", var address] when !address.StartsWith('-') => new Join(address),
        _ => new Invalid($"Cannot start with \"{string.Join(' ', arguments)}\": {Usage}"),
    };
}
