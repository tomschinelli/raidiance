namespace Raidiance.Connecting;

/// <summary>
/// Tells the Host in words whether friends on the internet can join, and what to do if they cannot. It says only what
/// the game knows.
/// </summary>
/// <remarks>
/// It puts together the <see cref="RouterAnswer"/>, the <see cref="InternetAddressKind"/> of the address in it and the
/// <see cref="PortCheckState"/>. It adds the <see cref="RouterGuide"/> only where that can help. <see cref="Menus.Lobby"/>
/// shows the text.
/// </remarks>
public static class RouterStatus
{
    public static string For(RouterAnswer answer, PortCheckState check, int port, string? localAddress)
    {
        if (InternetAddress.KindOf(answer.InternetAddress) == InternetAddressKind.NotPublic)
        {
            return $"Your router has no public internet address, only {answer.InternetAddress}. "
                + "Port forwarding will not help. Let someone else host, or use a VPN such as Tailscale.";
        }

        if (check == PortCheckState.Confirmed)
        {
            return $"Confirmed: your router sends UDP port {port} to this PC. Friends should be able to join with your internet address.";
        }

        var opened = answer.IsOpen
            ? $"Your router opened UDP port {port}."
            : $"Warning: {answer.Problem}.\n{RouterGuide.For(port, localAddress)}";
        return check switch
        {
            PortCheckState.Running => $"{opened}\nChecking whether the port can be reached...",
            PortCheckState.NotConfirmed => $"{opened}\nCould not confirm that friends can reach the port. "
                + "Many routers do not allow this check, so just let a friend try.",
            _ when answer.IsOpen => $"{opened} It did not say what your internet address is.",
            _ => opened,
        };
    }
}
