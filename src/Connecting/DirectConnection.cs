using System.Net;
using System.Net.Sockets;
using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// Makes the network connection between the computers of the Party, on a local network or on the internet.
/// </summary>
/// <remarks>
/// <see cref="PartyConnection"/> uses this class to host and to join, and <see cref="PortCheck"/> uses it to knock at
/// the internet address of the Host. The other classes only know the
/// <see cref="MultiplayerPeer"/>. Thus, you can add a different type of connection and not change them.
/// </remarks>
public static class DirectConnection
{
    // PROTOTYPE, was 7000. The variable lets several bot fights run at the same time.
    public static readonly int UdpPort = int.TryParse(System.Environment.GetEnvironmentVariable("PROTOTYPE_PORT"), out var port) ? port : 7200;

    // The most ENet can handle. The Party itself has no cap.
    private const int MostClients = 4095;

    // ENet waits longer after each message without an answer. This is how much longer the wait may get, as a factor,
    // before ENet gives up. It is ENet's default.
    private const int TimeoutFactor = 32;

    // In milliseconds. ENet never gives up before the shortest patience, and always after the longest.
    private const int ShortestConnectingPatience = 1000;
    private const int LongestConnectingPatience = 3000;

    // ENet asks less and less often, each time after twice as long, and only gives up when it would ask again. So it
    // takes up to twice this long, which is about 10 seconds.
    private const int UsualPatience = 4500;

    public static Error Host(out MultiplayerPeer peer)
    {
        var enet = new ENetMultiplayerPeer();
        peer = enet;

        // Asked first, because Godot logs an error when it fails to take the port, and a taken port is no error of the game.
        if (!PortIsFree())
        {
            return Error.CantCreate;
        }

        return enet.CreateServer(UdpPort, MostClients);
    }

    /// <summary>
    /// For the moment when the other computer has answered. From then on, a slow one is more likely than a missing one,
    /// so ENet waits longer than for the first answer. After about 10 seconds without a sign of life, it gives up.
    /// </summary>
    public static void WaitAsUsual(MultiplayerPeer peer, int playerId)
    {
        if (peer is ENetMultiplayerPeer enet)
        {
            enet.GetPeer(playerId).SetTimeout(TimeoutFactor, UsualPatience, UsualPatience);
        }
    }

    /// <summary>
    /// Whether anything has arrived since the last time it was asked, which includes ENet's own signs of life.
    /// </summary>
    public static bool HeardSomething(MultiplayerPeer peer) =>
        peer is ENetMultiplayerPeer enet
        && enet.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Disconnected
        && enet.Host.PopStatistic(ENetConnection.HostStatistic.ReceivedPackets) > 0;

    /// <summary>
    /// For the Host, about a player who must leave now. If that player does not answer, ENet gives up on them quickly.
    /// </summary>
    public static void ExpectToLeave(MultiplayerPeer peer, int playerId)
    {
        if (peer is ENetMultiplayerPeer enet)
        {
            GiveUpQuickly(enet.GetPeer(playerId));
        }
    }

    private static bool PortIsFree()
    {
        try
        {
            // As ENet does: on all addresses, of both kinds.
            using var socket = new Socket(AddressFamily.InterNetworkV6, SocketType.Dgram, ProtocolType.Udp)
            {
                DualMode = true,
            };
            socket.Bind(new IPEndPoint(IPAddress.IPv6Any, UdpPort));
            return true;
        }
        catch (SocketException error)
        {
            // Anything else, such as a PC without IPv6, does not say that the port is taken. ENet may still manage.
            return error.SocketErrorCode != SocketError.AddressAlreadyInUse;
        }
    }

    public static Error Join(string address, out MultiplayerPeer peer)
    {
        var enet = new ENetMultiplayerPeer();
        peer = enet;

        // Looked up first, because Godot logs an error for an unknown address, and a typing mistake is no error of the
        // game.
        var ip = IP.ResolveHostname(address);
        if (ip.Length == 0)
        {
            return Error.CantResolve;
        }

        var error = enet.CreateClient(ip, UdpPort);
        if (error == Error.Ok)
        {
            // ENet keeps trying for 30 seconds by default, which is too long to look at a screen that does nothing.
            foreach (var host in enet.Host.GetPeers())
            {
                GiveUpQuickly(host);
            }
        }

        return error;
    }

    private static void GiveUpQuickly(ENetPacketPeer peer) =>
        peer.SetTimeout(TimeoutFactor, ShortestConnectingPatience, LongestConnectingPatience);
}
