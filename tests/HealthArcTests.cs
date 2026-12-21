using Raidiance.Enemies;

namespace Raidiance.Tests;

public class HealthArcTests
{
    [Fact]
    public void Nothing_shows_at_full_health_or_once_dead()
    {
        Assert.False(HealthArc.IsShown(healthLeft: 30, max: 30));
        Assert.False(HealthArc.IsShown(healthLeft: 0, max: 30));
    }

    [Theory]
    [InlineData(20, 2 * Math.PI * 20 / 30)]
    [InlineData(15, Math.PI)]
    [InlineData(5, 2 * Math.PI * 5 / 30)]
    public void A_hurt_Stalker_shows_the_share_of_a_circle_that_is_left(float healthLeft, double radians)
    {
        Assert.True(HealthArc.IsShown(healthLeft, max: 30));
        Assert.Equal(radians, HealthArc.Sweep(healthLeft, max: 30), 4);
    }

    [Fact]
    public void Each_hit_shortens_it()
    {
        Assert.True(HealthArc.Sweep(Stalker.MaxHealth * 2 / 3, Stalker.MaxHealth)
                    > HealthArc.Sweep(Stalker.MaxHealth / 3, Stalker.MaxHealth));
    }
}
