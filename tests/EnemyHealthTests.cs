using Raidiance.Enemies;
using Raidiance.Weapons;

namespace Raidiance.Tests;

public class EnemyHealthTests
{
    [Fact]
    public void Three_direct_Shots_use_up_the_health_of_a_Stalker()
    {
        var health = new EnemyHealth(Stalker.MaxHealth);

        health.Hurt(Gun.BurstHurtAtCentre);
        health.Hurt(Gun.BurstHurtAtCentre);
        Assert.False(health.IsDead);
        health.Hurt(Gun.BurstHurtAtCentre);

        Assert.True(health.IsDead);
        Assert.Equal(0, health.Current);
    }

    [Fact]
    public void Health_does_not_come_back_and_the_dead_stay_dead()
    {
        var health = new EnemyHealth(30);
        health.Hurt(40);

        health.Hurt(-5);
        health.Hurt(0);

        Assert.True(health.IsDead);
        Assert.Equal(0, health.Current);
    }

    [Fact]
    public void Hurting_by_nothing_or_less_changes_nothing()
    {
        var health = new EnemyHealth(30);

        Assert.False(health.Hurt(0));
        Assert.False(health.Hurt(-3));
        Assert.Equal(30, health.Current);
    }
}
