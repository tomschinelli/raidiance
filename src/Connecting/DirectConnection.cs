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
    /// <summary>The port of the game: the one the Host takes, and the one a joining player knocks at.</summary>
    public static int UdpPort { get; } = ChosenUdpPort();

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
    /// Sets how long the other computer may be silent before ENet gives up on it: about 10 seconds. It is for the moment
    /// when that computer has answered. From then on, a slow one is more likely than a missing one, so ENet waits longer
    /// than for the first answer.
    /// </summary>
    public static void SetUsualPatienceWithSilence(MultiplayerPeer peer, int playerId)
    {
        if (peer is ENetMultiplayerPeer enet)
        {
            var other = enet.GetPeer(playerId);
            other.SetTimeout(TimeoutFactor, UsualPatience, UsualPatience);
            // PROTOTYPE: The last number is how much more ENet drops after each slow answer, which is 2 by default.
            // Without this, it drops most positions for some seconds after a computer stood still for a moment, as at
            // the start of a Raid, and then friends move in jerks.
            other.ThrottleConfigure(5000, 2, 0);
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

    private static int ChosenUdpPort()
    {
        var value = System.Environment.GetEnvironmentVariable(UdpPortVariable.Name);
        if (UdpPortVariable.Read(value) is { } port)
        {
            return port;
        }

        GD.PushError($"{UdpPortVariable.Name} is no port: \"{value}\". The game uses {UdpPortVariable.UsualPort}.");
        return UdpPortVariable.UsualPort;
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

/// <summary>
/// The environment variable that gives the game another UDP port than the usual one. Only the checks set it, so that
/// several of them can run on one PC.
/// </summary>
public static class UdpPortVariable
{
    public const string Name = "RAIDIANCE_PORT";
    public const int UsualPort = 7000;

    /// <summary>The port that this value of the variable chooses, or nothing if the value is no port.</summary>
    public static int? Read(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return UsualPort;
        }

        return ushort.TryParse(value, out var port) && port > 0 ? port : null;
    }
}
