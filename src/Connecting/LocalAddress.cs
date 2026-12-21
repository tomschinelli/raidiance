using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Raidiance.Connecting;

/// <summary>
/// Finds the address of this computer on the local network. The Host gives it to friends, who type it to join.
/// </summary>
/// <remarks>
/// A computer frequently has more than one address, because other programs add virtual networks. Friends are usually on
/// the network that has a router. Thus, this class prefers that address. <see cref="Menus.Lobby"/> shows it.
/// </remarks>
public static class LocalAddress
{
    /// <summary>Nothing if this computer is on no network.</summary>
    public static string? Find() => Choose(
        from network in NetworkInterface.GetAllNetworkInterfaces()
        where network.OperationalStatus == OperationalStatus.Up
        let properties = network.GetIPProperties()
        let hasRouter = properties.GatewayAddresses.Any(gateway => !gateway.Address.Equals(IPAddress.Any))
        from own in properties.UnicastAddresses
        select (own.Address, hasRouter));

    public static string? Choose(IEnumerable<(IPAddress Address, bool HasRouter)> own) => own
        .Where(one => one.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(one.Address))
        .OrderByDescending(one => one.HasRouter)
        .ThenBy(one => IsSelfAssigned(one.Address))
        .Select(one => one.Address.ToString())
        .FirstOrDefault();

    // What a computer gives itself when no router gives it an address.
    private static bool IsSelfAssigned(IPAddress address) => address.GetAddressBytes() is [169, 254, ..];
}
