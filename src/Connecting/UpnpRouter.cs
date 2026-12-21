using System;
using System.Net.Http;
using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// The real router, reached with UPnP, which Godot has built in. UPnP lets a program ask the router to open a port.
/// </summary>
/// <remarks>
/// <para><see cref="PortOpening"/> calls it away from the main thread. <see cref="RouterCalls"/> makes sure that there
/// is only one call at a time. The <see cref="Upnp"/> object is kept so that <see cref="Close"/> reaches the same
/// router.</para>
/// <para>Godot does not accept a router that has no public address, and does not say which address it has. This class
/// then asks for the address with the help of <see cref="RouterDescription"/>, and leaves the port alone.</para>
/// </remarks>
public sealed class UpnpRouter : IRouter
{
    private const string Description = "raidiance";
    private static readonly System.Net.Http.HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(2) };
    private Upnp? _upnp;

    public RouterAnswer Open(int port)
    {
        var upnp = new Upnp();
        if ((Upnp.UpnpResult)upnp.Discover() != Upnp.UpnpResult.Success || upnp.GetDeviceCount() == 0)
        {
            return new RouterAnswer(false, null, "No router answered with UPnP");
        }

        if (upnp.GetGateway() is not { } gateway || !gateway.IsValidGateway())
        {
            return AnswerOfRefusedRouter(upnp);
        }

        var address = KnownOrNothing(gateway.QueryExternalAddress());
        var added = (Upnp.UpnpResult)upnp.AddPortMapping(port, port, Description, "UDP");
        if (added != Upnp.UpnpResult.Success)
        {
            return new RouterAnswer(false, address, $"The router refused to open the port ({added})");
        }

        _upnp = upnp;
        return new RouterAnswer(true, address, null);
    }

    public void Close(int port)
    {
        _upnp?.DeletePortMapping(port, "UDP");
        _upnp = null;
    }

    private static RouterAnswer AnswerOfRefusedRouter(Upnp upnp)
    {
        for (var index = 0; index < upnp.GetDeviceCount(); index++)
        {
            // What Godot calls a router that is connected, but has no public address or did not tell it.
            var device = upnp.GetDevice(index);
            if (device.IgdStatus == UpnpDevice.IgdStatusEnum.Disconnected)
            {
                return new RouterAnswer(false, AskAddress(device), "The router did not tell an internet address that friends can use");
            }
        }

        return new RouterAnswer(false, null, "No router answered with UPnP");
    }

    private static string? AskAddress(UpnpDevice device)
    {
        string description;
        try
        {
            description = Http.GetStringAsync(device.DescriptionUrl).GetAwaiter().GetResult();
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException
            or InvalidOperationException or UriFormatException)
        {
            return null;
        }

        foreach (var connection in RouterDescription.ConnectionsIn(description, device.DescriptionUrl))
        {
            device.IgdControlUrl = connection.ControlUrl;
            device.IgdServiceType = connection.ServiceType;
            // Godot asks only a router that it accepts.
            device.IgdStatus = UpnpDevice.IgdStatusEnum.Ok;
            if (KnownOrNothing(device.QueryExternalAddress()) is { } address)
            {
                return address;
            }
        }

        return null;
    }

    private static string? KnownOrNothing(string address) =>
        InternetAddress.KindOf(address) == InternetAddressKind.Unknown ? null : address;
}
