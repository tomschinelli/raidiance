using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// The real router, reached with UPnP, which Godot has built in. UPnP lets a program ask the router to open a port.
/// </summary>
/// <remarks>
/// <para><see cref="PortOpening"/> calls it on another thread, because the search for the router takes seconds and the
/// picture of the game would freeze. <see cref="RouterCalls"/> makes sure that there is only one call at a time. This
/// class keeps the <see cref="Upnp"/> object, so that <see cref="Close"/> reaches the same router.</para>
/// <para>Godot does not accept a router that has no public address, and does not say which address it has. This class
/// then asks for the address with the help of <see cref="RouterDescription"/>, and leaves the port alone.</para>
/// </remarks>
public sealed class UpnpRouter : IRouter
{
    private const string Description = "raidiance";
    private const string NoUsableAddress = "The router did not tell an internet address that friends can use";

    // Any device on the network can claim to be a router, so it gets little time and memory, and cannot send the game
    // to another place.
    private static readonly System.Net.Http.HttpClient Http = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
    {
        Timeout = TimeSpan.FromSeconds(2),
        MaxResponseContentBufferSize = 256 * 1024,
    };

    private Upnp? _upnp;

    /// <summary>What the search found: a router that can open the port, or else the problem, and the internet address.</summary>
    private sealed record Found(Upnp? Router, string? InternetAddress, string? Problem);

    public RouterAnswer Open(int port, CancellationToken stopped)
    {
        // Nothing can interrupt the search of Godot. It changes nothing on the router, so when hosting stops, it may end
        // alone, and quitting does not wait for it.
        var (upnp, address, noRouter) = Task.Run(() => Find(stopped), stopped).WaitAsync(stopped).GetAwaiter().GetResult();
        if (upnp is null)
        {
            return new RouterAnswer(false, address, noRouter);
        }

        stopped.ThrowIfCancellationRequested();
        var added = Add(upnp, port);
        if (AnswerIsLost(added))
        {
            // The router may have opened the port all the same. A second request finds out. It does no harm to the port
            // of this PC, and the router refuses it if the port belongs to another one.
            added = Add(upnp, port);
        }

        if (added != Upnp.UpnpResult.Success)
        {
            var problem = AnswerIsLost(added)
                ? "The router did not answer the request to open the port"
                : $"The router refused to open the port ({added})";
            return new RouterAnswer(false, address, problem);
        }

        _upnp = upnp;
        return new RouterAnswer(true, address, null);
    }

    public void Close(int port)
    {
        _upnp?.DeletePortMapping(port, "UDP");
        _upnp = null;
    }

    private static Upnp.UpnpResult Add(Upnp upnp, int port) =>
        (Upnp.UpnpResult)upnp.AddPortMapping(port, port, Description, "UDP");

    private static bool AnswerIsLost(Upnp.UpnpResult result) =>
        result is Upnp.UpnpResult.HttpError or Upnp.UpnpResult.InvalidResponse or Upnp.UpnpResult.UnknownError;

    // Only reads from the router.
    private static Found Find(CancellationToken stopped)
    {
        var upnp = new Upnp();
        if ((Upnp.UpnpResult)upnp.Discover() != Upnp.UpnpResult.Success || upnp.GetDeviceCount() == 0)
        {
            return new Found(null, null, "No router answered with UPnP");
        }

        stopped.ThrowIfCancellationRequested();
        return upnp.GetGateway() is { } gateway
            ? new Found(upnp, KnownOrNothing(gateway.QueryExternalAddress()), null)
            : LookAtRefusedRouters(upnp, stopped);
    }

    private static Found LookAtRefusedRouters(Upnp upnp, CancellationToken stopped)
    {
        var problem = "The router answered, but the game cannot open the port with UPnP";
        for (var index = 0; index < upnp.GetDeviceCount(); index++)
        {
            stopped.ThrowIfCancellationRequested();

            // What Godot calls a router that is connected, but has no public address or did not tell it.
            var device = upnp.GetDevice(index);
            if (device.IgdStatus == UpnpDevice.IgdStatusEnum.Disconnected)
            {
                problem = NoUsableAddress;
                if (AskAddress(device, stopped) is { } address)
                {
                    return new Found(null, address, problem);
                }
            }
        }

        return new Found(null, null, problem);
    }

    private static string? AskAddress(UpnpDevice device, CancellationToken stopped)
    {
        if (!Uri.TryCreate(device.DescriptionUrl, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttp)
        {
            return null;
        }

        string description;
        try
        {
            description = Http.GetStringAsync(url, stopped).GetAwaiter().GetResult();
        }
        catch (Exception error) when (error is HttpRequestException or InvalidOperationException
            || (error is OperationCanceledException && !stopped.IsCancellationRequested))
        {
            return null;
        }

        foreach (var connection in RouterDescription.ConnectionsIn(description, url))
        {
            stopped.ThrowIfCancellationRequested();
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
