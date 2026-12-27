using Raidiance.Enemies;

namespace Raidiance.Tests;

public class EnemyHealthTests
{
    [Fact]
    public void An_Enemy_dies_when_the_hurts_add_up_to_its_health()
    {
        var health = new EnemyHealth(30);

        health.Hurt(10);
        health.Hurt(10);
        Assert.False(health.IsDead);
        health.Hurt(10);

        Assert.True(health.IsDead);
        Assert.Equal(0, health.Current);
    }

    [Fact]
    public void Health_does_not_come_back_and_the_dead_stay_dead()
    {
        var health = new EnemyHealth(30);
        health.Hurt(40);

        Assert.False(health.Hurt(5));
        Assert.True(health.IsDead);
        Assert.Equal(0, health.Current);
    }
}
