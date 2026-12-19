using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// Connects a Party over the local network or the internet. The rest of the game sees only the
/// <see cref="MultiplayerPeer"/>, so another way of connecting can stand beside this one.
/// </summary>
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
