using Godot;
using Raidiance.Raiders;
using Raidiance.Shared;

namespace Raidiance.Tests;

public class SmoothingTests
{
    private static readonly Vector2 Start = Vector2.Zero;
    private static readonly Vector2 Target = new(20, 0);

    [Fact]
    public void A_position_glides_towards_where_the_host_says_it_is()
    {
        var shown = Smoothing.Position(Start, Target, seconds: 1 / 60f);

        Assert.InRange(shown.X, 1, 19);
    }

    [Fact]
    public void It_arrives_shortly_after()
    {
        var shown = Smoothing.Position(Start, Target, seconds: 0.5f);

        Assert.Equal(20, shown.X, tolerance: 0.1f);
    }

    [Fact]
    public void The_frame_rate_does_not_change_how_fast_it_glides()
    {
        var inOneFrame = Smoothing.Position(Start, Target, seconds: 1 / 30f);
        var inTwoFrames = Smoothing.Position(
            Smoothing.Position(Start, Target, seconds: 1 / 60f), Target, seconds: 1 / 60f);

        Assert.Equal(inOneFrame.X, inTwoFrames.X, tolerance: 0.001f);
    }

    [Fact]
    public void A_jump_across_the_Room_is_shown_at_once()
    {
        var farAway = new Vector2(500, 0);

        Assert.Equal(farAway, Smoothing.Position(Start, farAway, seconds: 1 / 60f));
    }

    [Fact]
    public void An_angle_turns_the_short_way_round()
    {
        var shown = Smoothing.Angle(Mathf.DegToRad(170), Mathf.DegToRad(-170), seconds: 1 / 60f);

        Assert.InRange(Mathf.PosMod(Mathf.RadToDeg(shown), 360), 171, 189);
    }
}
