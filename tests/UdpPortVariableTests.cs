using Raidiance.Connecting;

namespace Raidiance.Tests;

public class UdpPortVariableTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Without_a_value_the_game_uses_port_7000(string? value)
    {
        Assert.Equal(7000, UdpPortVariable.Read(value));
    }

    [Fact]
    public void A_port_in_the_variable_is_used()
    {
        Assert.Equal(23456, UdpPortVariable.Read("23456"));
    }

    [Theory]
    [InlineData("seven")]
    [InlineData("0")]
    [InlineData("65536")]
    public void A_value_that_is_no_port_is_refused(string value)
    {
        Assert.Null(UdpPortVariable.Read(value));
    }
}
