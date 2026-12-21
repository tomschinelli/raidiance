using Raidiance.Connecting;

namespace Raidiance.Tests;

public class LaunchOptionsTests
{
    [Fact]
    public void Host_option_hosts()
    {
        Assert.Equal(new LaunchOptions.Host(), LaunchOptions.Parse(["--host"]));
    }

    [Fact]
    public void Join_option_joins_the_given_address()
    {
        Assert.Equal(new LaunchOptions.Join("192.168.1.20"), LaunchOptions.Parse(["--join", "192.168.1.20"]));
    }

    [Fact]
    public void Without_options_the_player_gets_the_menu()
    {
        Assert.Equal(new LaunchOptions.Menu(), LaunchOptions.Parse([]));
    }

    [Theory]
    [InlineData("--join")]
    [InlineData("--join", "--host")]
    [InlineData("--host", "--join", "127.0.0.1")]
    [InlineData("--hots")]
    public void Anything_else_is_refused_rather_than_guessed(params string[] arguments)
    {
        Assert.IsType<LaunchOptions.Invalid>(LaunchOptions.Parse(arguments));
    }
}
