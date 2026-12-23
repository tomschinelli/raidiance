using Raidiance.Connecting;

namespace Raidiance.Tests;

public class PartyNamesTests
{
    private readonly PartyNames _names = new();

    [Fact]
    public void Everyone_is_listed_in_the_order_they_joined()
    {
        _names.Add(1, "Anna");
        _names.Add(900, "Ben");
        _names.Add(30, "Cleo");

        Assert.Equal(["Anna", "Ben", "Cleo"], Listed());
    }

    [Fact]
    public void Each_name_comes_with_the_player_it_belongs_to()
    {
        _names.Add(1, "Anna");
        _names.Add(900, "Anna");

        Assert.Equal([(1L, "Anna"), (900L, "Anna")], _names.InJoiningOrder);
    }

    [Fact]
    public void Someone_who_leaves_is_no_longer_listed()
    {
        _names.Add(1, "Anna");
        _names.Add(900, "Ben");
        _names.Add(30, "Cleo");

        _names.Remove(900);

        Assert.Equal(["Anna", "Cleo"], Listed());
    }

    [Fact]
    public void Two_players_may_have_the_same_name()
    {
        _names.Add(1, "Anna");
        _names.Add(900, "Anna");

        Assert.Equal(["Anna", "Anna"], Listed());
    }

    [Fact]
    public void A_player_who_says_their_name_again_is_listed_once()
    {
        _names.Add(1, "Anna");
        _names.Add(900, "Ben");
        _names.Add(1, "Anne");

        Assert.Equal(["Anne", "Ben"], Listed());
    }

    [Theory]
    [InlineData("  Anna ", "Anna")]
    [InlineData("", "Raider")]
    [InlineData("   ", "Raider")]
    [InlineData("An\nna", "Anna")]
    [InlineData("Anna with a far too long name", "Anna with a far too")]
    public void A_name_always_fits_on_one_line_of_the_list(string given, string listed)
    {
        _names.Add(1, given);

        Assert.Equal([listed], Listed());
    }

    private IEnumerable<string> Listed() => _names.InJoiningOrder.Select(player => player.Name);
}
