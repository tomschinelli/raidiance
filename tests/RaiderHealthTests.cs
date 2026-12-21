using Raidiance.Raiders;

namespace Raidiance.Tests;

public class RaiderHealthTests
{
    private readonly RaiderHealth _health = new();

    [Fact]
    public void A_Raider_starts_with_full_health_and_each_Strike_takes_a_third()
    {
        Assert.Equal(1, _health.Fraction);

        Assert.False(_health.Strike());
        Assert.Equal(2 / 3f, _health.Fraction, tolerance: 0.001f);
        Assert.False(_health.Strike());
        Assert.Equal(1 / 3f, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void The_third_Strike_runs_health_out_and_until_Downed_exists_gives_it_back_in_full()
    {
        _health.Strike();
        _health.Strike();

        Assert.True(_health.Strike());

        Assert.Equal(1, _health.Fraction);
    }

    [Fact]
    public void Nothing_comes_back_during_the_8_seconds_after_being_hurt()
    {
        _health.Strike();

        Tick(RaiderHealth.UnhurtSeconds - 0.1f);

        Assert.Equal(2 / 3f, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void A_new_Strike_starts_the_8_seconds_again()
    {
        _health.Strike();
        Tick(RaiderHealth.UnhurtSeconds - 0.1f);
        _health.Strike();

        Tick(RaiderHealth.UnhurtSeconds - 0.1f);

        Assert.Equal(1 / 3f, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void Health_recovers_from_empty_to_full_in_10_seconds_once_8_have_passed()
    {
        _health.Set(0);
        Tick(RaiderHealth.UnhurtSeconds);

        Tick(5);
        Assert.Equal(0.5f, _health.Fraction, tolerance: 0.01f);
        Tick(5);
        Assert.Equal(1, _health.Fraction, tolerance: 0.001f);
    }

    [Fact]
    public void Recovery_never_goes_beyond_full()
    {
        _health.Strike();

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

    private void Tick(float seconds)
    {
        const float Step = 1 / 60f;
        for (var passed = 0f; passed < seconds - Step / 2; passed += Step)
        {
            _health.Tick(Step);
        }
    }
}
