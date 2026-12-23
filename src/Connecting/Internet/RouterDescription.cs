using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Raidiance.Connecting;

/// <summary>
/// Reads the text in which a router describes itself, and finds where a program can ask it for its internet address.
/// </summary>
/// <remarks>
/// Godot does this itself for most routers, but not for a router without a public address. The Host of such a router
/// must hear that port forwarding will not help. Thus, <see cref="UpnpRouter"/> reads the description in that case.
/// </remarks>
public static class RouterDescription
{
    // The two ways in which a router can be connected to the internet, each in several versions.
    private static readonly string[] ConnectionTypes =
    [
        "urn:schemas-upnp-org:service:WANIPConnection:",
        "urn:schemas-upnp-org:service:WANPPPConnection:",
    ];

    /// <summary>One service of the router that knows the internet address.</summary>
    public sealed record Connection(string ServiceType, string ControlUrl);

    /// <param name="xml">The description, as the router sent it.</param>
    /// <param name="url">Where it came from, because the router leaves out the start of its own addresses.</param>
    /// <returns>
    /// Only services at the same host as the description. Nothing if this is not a description of a router.
    /// </returns>
    public static IReadOnlyList<Connection> ConnectionsIn(string xml, Uri url)
    {
        XDocument description;
        try
        {
            description = XDocument.Parse(xml);
        }
        catch (XmlException)
        {
            return [];
        }

        var start = Value(description.Root!, "URLBase") is { Length: > 0 } other ? other : url.ToString();
        return
        [
            .. from service in description.Descendants()
               where service.Name.LocalName == "service"
               let type = Value(service, "serviceType")
               where type is not null && ConnectionTypes.Any(type.StartsWith)
               let control = Value(service, "controlURL")
               let address = AddressOnRouter(start, control, url)
               where address is not null
               select new Connection(type, address),
        ];
    }

    // Any device on the network can send a description. It must not lead the game to another place.
    private static string? AddressOnRouter(string start, string? control, Uri router) =>
        Uri.TryCreate(start, UriKind.Absolute, out var absoluteStart)
        && Uri.TryCreate(absoluteStart, control, out var address)
        && address.Scheme == Uri.UriSchemeHttp
        && address.Host == router.Host
            ? address.ToString()
            : null;

    private static string? Value(XElement parent, string name) =>
        parent.Elements().FirstOrDefault(child => child.Name.LocalName == name)?.Value.Trim();
}
