using Raidiance.Connecting;

namespace Raidiance.Tests;

public class InternetAddressTests
{
    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("1.1.1.1")]
    [InlineData("9.255.255.255")]
    [InlineData("11.0.0.0")]
    [InlineData("100.63.255.255")]
    [InlineData("100.128.0.0")]
    [InlineData("172.15.255.255")]
    [InlineData("172.32.0.0")]
    [InlineData("192.0.1.1")]
    [InlineData("192.167.255.255")]
    [InlineData("192.169.0.0")]
    [InlineData("223.255.255.255")]
    public void Friends_can_send_to_a_public_address(string address) =>
        Assert.Equal(InternetAddressKind.Public, InternetAddress.KindOf(address));

    [Theory]
    [InlineData("10.0.0.0")]
    [InlineData("10.255.255.255")]
    [InlineData("172.16.0.0")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.0.1")]
    [InlineData("192.168.255.255")]
    [InlineData("127.0.0.1")]
    [InlineData("169.254.10.10")]
    [InlineData("198.18.0.1")]
    [InlineData("198.19.255.255")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    public void An_address_of_an_inner_network_is_not_public(string address) =>
        Assert.Equal(InternetAddressKind.NotPublic, InternetAddress.KindOf(address));

    [Theory]
    [InlineData("100.64.0.0")]
    [InlineData("100.100.1.2")]
    [InlineData("100.127.255.255")]
    [InlineData("192.0.0.2")]
    public void An_address_that_a_provider_shares_is_not_public(string address) =>
        Assert.Equal(InternetAddressKind.NotPublic, InternetAddress.KindOf(address));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0.0.0.0")]
    [InlineData("(null)")]
    [InlineData("2001:db8::1")]
    public void No_address_is_unknown_and_not_called_not_public(string? address) =>
        Assert.Equal(InternetAddressKind.Unknown, InternetAddress.KindOf(address));
}
