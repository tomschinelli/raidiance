using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// The real router, reached with UPnP, which Godot has built in. UPnP lets a program ask the router to open a port.
/// </summary>
/// <remarks>
/// <see cref="PortOpening"/> calls it away from the main thread. <see cref="RouterCalls"/> makes sure that there is
/// only one call at a time. The <see cref="Upnp"/> object is kept so that <see cref="Close"/> reaches the same router.
/// </remarks>
public sealed class UpnpRouter : IRouter
{
    private const string Description = "raidiance";
    private Upnp? _upnp;

    public RouterAnswer Open(int port)
    {
        var upnp = new Upnp();
        var discovered = (Upnp.UpnpResult)upnp.Discover();
        if (discovered != Upnp.UpnpResult.Success || upnp.GetGateway() is not { } gateway || !gateway.IsValidGateway())
        {
            return new RouterAnswer(false, null, "No router answered with UPnP");
        }

        var added = (Upnp.UpnpResult)upnp.AddPortMapping(port, port, Description, "UDP");
        if (added != Upnp.UpnpResult.Success)
        {
            return new RouterAnswer(false, null, $"The router refused to open the port ({added})");
        }

        _upnp = upnp;
        var address = upnp.QueryExternalAddress();
        return new RouterAnswer(true, string.IsNullOrEmpty(address) ? null : address, null);
    }

    public void Close(int port)
    {
        _upnp?.DeletePortMapping(port, "UDP");
        _upnp = null;
    }
}
