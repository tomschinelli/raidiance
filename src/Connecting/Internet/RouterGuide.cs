namespace Raidiance.Connecting;

/// <summary>
/// The short guide for a Host whose router the game could not open. It tells the Host what to do by hand.
/// </summary>
/// <remarks><see cref="RouterStatus"/> adds it when <see cref="PortOpening"/> reports a problem that it can solve.</remarks>
public static class RouterGuide
{
    public static string For(int port, string? localAddress)
    {
        var pc = localAddress is null ? "this PC" : $"this PC ({localAddress})";
        return $"Open UDP port {port} in your router and send it to {pc}. "
            + $"The Windows firewall must also allow the game to receive on UDP port {port}.";
    }
}
