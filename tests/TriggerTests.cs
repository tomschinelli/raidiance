using Raidiance.Weapons;

namespace Raidiance.Tests;

public class TriggerTests
{
    private const float Tick = 1f / 60;

    private readonly Trigger _trigger = new(shotsPerSecond: 3);

    [Fact]
    public void Pulling_the_trigger_fires_at_once()
    {
        Assert.True(_trigger.Fires(held: true, Tick));
    }

    [Fact]
    public void Nothing_fires_while_the_trigger_is_let_go()
    {
        Assert.Equal(0, ShotsWhile(held: true, seconds: 0) + ShotsWhile(held: false, seconds: 5));
    }

    [Theory]
    [InlineData(1, 3)]
    [InlineData(2, 6)]
    [InlineData(10, 30)]
    public void Holding_the_trigger_fires_at_the_fire_rate(float seconds, int shots)
    {
        Assert.Equal(shots, ShotsWhile(held: true, seconds));
    }

    [Fact]
    public void Pulling_again_and_again_fires_no_faster_than_holding()
    {
        var shots = 0;
        for (var tick = 0; tick < 60; tick++)
        {
            shots += _trigger.Fires(held: tick % 2 == 0, Tick) ? 1 : 0;
        }

        Assert.Equal(3, shots);
    }

    [Fact]
    public void A_pause_saves_up_no_shots()
    {
        ShotsWhile(held: false, seconds: 5);

        Assert.Equal(3, ShotsWhile(held: true, seconds: 1));
    }

    private int ShotsWhile(bool held, float seconds)
    {
        var shots = 0;
        for (var tick = 0; tick < Math.Round(seconds / Tick); tick++)
        {
            shots += _trigger.Fires(held, Tick) ? 1 : 0;
        }

        return shots;
    }
}
