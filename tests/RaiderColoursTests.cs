using Raidiance.Raiders;

namespace Raidiance.Tests;

public class RaiderColoursTests
{
    [Fact]
    public void Every_Raider_in_a_Party_of_five_has_a_colour_of_their_own()
    {
        var party = new List<int>();
        for (var raider = 0; raider < 5; raider++)
        {
            party.Add(RaiderColours.LeastWorn(party));
        }

        Assert.Equal(5, party.Select(RaiderColours.Get).Distinct().Count());
    }

    [Fact]
    public void The_colour_of_a_Raider_who_left_is_free_again()
    {
        Assert.Equal(1, RaiderColours.LeastWorn([0, 2]));
    }

    [Fact]
    public void A_larger_Party_shares_the_colours_evenly()
    {
        var everyColourOnce = Enumerable.Range(0, RaiderColours.Count).ToList();

        Assert.Equal(0, RaiderColours.LeastWorn(everyColourOnce));
        Assert.Equal(1, RaiderColours.LeastWorn([.. everyColourOnce, 0]));
    }
}
