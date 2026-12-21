using Raidiance.Connecting;

namespace Raidiance.Tests;

public class RouterGuideTests
{
    [Fact]
    public void The_guide_names_the_port_and_the_address_of_this_PC()
    {
        var guide = RouterGuide.For(7000, "192.168.1.20");

        Assert.Contains("UDP port 7000", guide);
        Assert.Contains("192.168.1.20", guide);
        Assert.Contains("firewall", guide);
    }

    [Fact]
    public void The_guide_still_helps_on_a_PC_without_a_network()
    {
        Assert.Contains("UDP port 7000", RouterGuide.For(7000, null));
    }
}
