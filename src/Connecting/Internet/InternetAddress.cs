using System.Net;
using System.Net.Sockets;

namespace Raidiance.Connecting;

/// <summary>
/// What the game knows about the address that the router says it has on the internet.
/// </summary>
public enum InternetAddressKind
{
    /// <summary>The router told no address, or nothing that is one.</summary>
    Unknown,

    /// <summary>Friends on the internet can send to it.</summary>
    Public,

    /// <summary>
    /// It is only valid inside a home network or the network of an internet provider. Friends cannot send to it.
    /// </summary>
    NotPublic,
}

/// <summary>
/// Tells whether the address of a router is a public one. Without a public address, an open port in the router does not
/// let friends in.
/// </summary>
/// <remarks>
/// Some internet providers have too few addresses. They let many customers share one, and the router of a customer then
/// has an address from a special range. <see cref="RouterStatus"/> tells the Host what that means.
/// </remarks>
public static class InternetAddress
{
    public static InternetAddressKind KindOf(string? address)
    {
        // Routers speak of their IPv4 address when a program asks with UPnP.
        if (!IPAddress.TryParse(address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
        {
            return InternetAddressKind.Unknown;
        }

        return ip.GetAddressBytes() switch
        {
            // Such as 0.0.0.0, which routers say when they have none.
            [0, ..] => InternetAddressKind.Unknown,

            // Home networks.
            [10, ..] or [172, >= 16 and <= 31, ..] or [192, 168, ..] => InternetAddressKind.NotPublic,

            // Shared by customers of a provider, in two ways.
            [100, >= 64 and <= 127, ..] or [192, 0, 0, _] => InternetAddressKind.NotPublic,

            // This PC itself, self-assigned, network tests, and everything from multicast on.
            [127, ..] or [169, 254, ..] or [198, 18 or 19, ..] or [>= 224, ..] => InternetAddressKind.NotPublic,

            _ => InternetAddressKind.Public,
        };
    }
}
