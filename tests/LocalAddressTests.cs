using System.Net;
using Raidiance.Connecting;

namespace Raidiance.Tests;

public class LocalAddressTests
{
    [Fact]
    public void The_address_on_the_network_with_a_router_wins_over_that_of_a_virtual_one()
    {
        Assert.Equal("192.168.1.20", Choose(("172.20.0.1", false), ("192.168.1.20", true)));
    }

    [Fact]
    public void Without_a_router_any_address_on_a_network_will_do()
    {
        Assert.Equal("10.0.0.5", Choose(("10.0.0.5", false)));
    }

    [Fact]
    public void An_address_that_the_PC_gave_itself_is_the_last_resort()
    {
        Assert.Equal("10.0.0.5", Choose(("169.254.7.7", false), ("10.0.0.5", false)));
        Assert.Equal("169.254.7.7", Choose(("169.254.7.7", false)));
    }

    [Fact]
    public void Addresses_that_only_reach_the_PC_itself_or_are_not_IPv4_do_not_count()
    {
        Assert.Null(Choose(("127.0.0.1", false), ("fe80::1", true)));
    }

    private static string? Choose(params (string Address, bool HasRouter)[] own) =>
        LocalAddress.Choose(own.Select(one => (IPAddress.Parse(one.Address), one.HasRouter)));
}
