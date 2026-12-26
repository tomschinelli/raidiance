using Raidiance.Raiders;

namespace Raidiance.Tests;

public class RaiderHealthTests
{
    private readonly RaiderHealth _health = new();

    [Fact]
    public void A_Raider_starts_with_full_health_and_each_Strike_takes_a_third()
    {
        Assert.Equal(1, _health.Fraction);

        _health.TakeStrike();
        Assert.Equal(2 / 3f, _health.Fraction, tolerance: 0.001f);
        _health.TakeStrike();
        Assert.Equal(1 / 3f, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void The_third_Strike_makes_a_Raider_Downed()
    {
        _health.TakeStrike();
        _health.TakeStrike();
        Assert.False(_health.IsDowned);

        _health.TakeStrike();

        Assert.True(_health.IsDowned);
        Assert.Equal(0, _health.Fraction);
    }

    [Fact]
    public void The_health_of_a_Downed_Raider_does_not_come_back_by_itself()
    {
        BeDowned();

        Tick(60);

        Assert.True(_health.IsDowned);
        Assert.Equal(0, _health.Fraction);
    }

    [Fact]
    public void Nothing_hurts_a_Downed_Raider_further()
    {
        BeDowned();

        _health.TakeStrike();

        Assert.Equal(0, _health.Fraction);
    }

    [Fact]
    public void Nothing_comes_back_during_the_8_seconds_after_being_hurt()
    {
        _health.TakeStrike();

        Tick(RaiderHealth.UnhurtSeconds - 0.1f);

        Assert.Equal(2 / 3f, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void A_new_Strike_starts_the_8_seconds_again()
    {
        _health.TakeStrike();
        Tick(RaiderHealth.UnhurtSeconds - 0.1f);
        _health.TakeStrike();

        Tick(RaiderHealth.UnhurtSeconds - 0.1f);

        Assert.Equal(1 / 3f, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void Health_recovers_a_tenth_every_second_once_8_have_passed()
    {
        _health.Set(0.1f);
        Tick(RaiderHealth.UnhurtSeconds);

        Tick(4);
        Assert.Equal(0.5f, _health.Fraction, tolerance: 0.01f);
        Tick(5);
        Assert.Equal(1, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void Recovery_never_goes_beyond_full()
    {
        _health.TakeStrike();

        Tick(60);

        Assert.Equal(1, _health.Fraction);
    }

    [Fact]
    public void Setting_the_health_the_host_sent_counts_as_being_hurt()
    {
        _health.Set(0.5f);
        Tick(RaiderHealth.UnhurtSeconds - 0.1f);

        Assert.Equal(0.5f, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void A_revived_Raider_stands_up_with_a_third_of_their_health()
    {
        BeDowned();

        _health.StandUp();

        Assert.False(_health.IsDowned);
        Assert.Equal(1 / 3f, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void A_revived_Raider_is_Downed_again_by_the_next_Strike()
    {
        BeDowned();
        _health.StandUp();

        _health.TakeStrike();

        Assert.True(_health.IsDowned);
    }

    [Fact]
    public void The_health_of_a_revived_Raider_comes_back_after_8_seconds()
    {
        BeDowned();
        _health.StandUp();

        Tick(RaiderHealth.UnhurtSeconds - 0.1f);
        Assert.Equal(1 / 3f, _health.Fraction, tolerance: 0.001f);

        Tick(1.1f);
        Assert.Equal(1 / 3f + 0.1f, _health.Fraction, tolerance: 0.01f);
    }

    private void BeDowned()
    {
        for (var strike = 0; strike < RaiderHealth.StrikesToEmpty; strike++)
        {
            _health.TakeStrike();
        }
    }

    private void Tick(float seconds)
    {
        const float Step = 1 / 60f;
        for (var passed = 0f; passed < seconds - Step / 2; passed += Step)
        {
            _health.Tick(Step);
        }
    }
}
