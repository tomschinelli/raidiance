using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// Makes the network connection between the computers of the Party, on a local network or on the internet.
/// </summary>
/// <remarks>
/// <see cref="Party"/> uses this class to host and to join. The other classes only know the <see cref="MultiplayerPeer"/>.
/// Thus, you can add a different type of connection and not change them.
/// </remarks>
public static class DirectConnection
{
    public const int UdpPort = 7000;

    // The most ENet can handle. The Party itself has no cap.
    private const int MostClients = 4095;

    public static Error Host(out MultiplayerPeer peer)
    {
        var enet = new ENetMultiplayerPeer();
        peer = enet;
        return enet.CreateServer(UdpPort, MostClients);
    }

    public static Error Join(string address, out MultiplayerPeer peer)
    {
        var enet = new ENetMultiplayerPeer();
        peer = enet;
        return enet.CreateClient(address, UdpPort);
    }
}
