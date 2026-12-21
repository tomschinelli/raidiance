using Raidiance.Connecting;

namespace Raidiance.Tests;

public class RouterDescriptionTests
{
    private static readonly Uri Url = new("http://192.168.1.1:5000/rootDesc.xml");

    [Fact]
    public void The_connection_to_the_internet_is_found_deep_inside_the_description()
    {
        var connection = Assert.Single(RouterDescription.ConnectionsIn(Router(urlBase: ""), Url));

        Assert.Equal("urn:schemas-upnp-org:service:WANIPConnection:1", connection.ServiceType);
        Assert.Equal("http://192.168.1.1:5000/ctl/IPConn", connection.ControlUrl);
    }

    [Fact]
    public void A_router_can_say_that_its_addresses_start_elsewhere()
    {
        var router = Router(urlBase: "<URLBase>http://192.168.1.1:80/</URLBase>");

        Assert.Equal("http://192.168.1.1/ctl/IPConn", Assert.Single(RouterDescription.ConnectionsIn(router, Url)).ControlUrl);
    }

    [Theory]
    [InlineData("http://[broken")]
    [InlineData("http://8.8.8.8/ctl/IPConn")]
    [InlineData("//8.8.8.8/ctl/IPConn")]
    [InlineData("https://192.168.1.1/ctl/IPConn")]
    [InlineData("file:///C:/ctl/IPConn")]
    public void An_address_that_is_broken_or_not_on_the_router_is_skipped(string control) =>
        Assert.Empty(RouterDescription.ConnectionsIn(Router(urlBase: "", control), Url));

    [Theory]
    [InlineData("nonsense")]
    [InlineData("http://8.8.8.8/")]
    public void A_start_that_is_broken_or_not_on_the_router_has_no_connection(string start) =>
        Assert.Empty(RouterDescription.ConnectionsIn(Router($"<URLBase>{start}</URLBase>"), Url));

    [Theory]
    [InlineData("")]
    [InlineData("<html><p>Log in</html>")]
    [InlineData("<root><device/></root>")]
    public void Anything_else_has_no_connection(string text) =>
        Assert.Empty(RouterDescription.ConnectionsIn(text, Url));

    private static string Router(string urlBase, string control = "/ctl/IPConn") => $"""
        <?xml version="1.0"?>
        <root xmlns="urn:schemas-upnp-org:device-1-0">{urlBase}
          <device>
            <deviceType>urn:schemas-upnp-org:device:InternetGatewayDevice:1</deviceType>
            <serviceList><service>
              <serviceType>urn:schemas-upnp-org:service:Layer3Forwarding:1</serviceType>
              <controlURL>/ctl/L3F</controlURL>
            </service></serviceList>
            <deviceList><device><deviceList><device><serviceList><service>
              <serviceType>urn:schemas-upnp-org:service:WANIPConnection:1</serviceType>
              <controlURL>{control}</controlURL>
            </service></serviceList></device></deviceList></device></deviceList>
          </device>
        </root>
        """;
}
