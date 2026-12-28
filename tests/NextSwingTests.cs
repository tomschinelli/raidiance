using Raidiance.Weapons;

namespace Raidiance.Tests;

public class NextSwingTests
{
    private const float Frame = 0.01f;

    // A Swing every second, and a click counts from 0.3 seconds before that.
    private readonly NextSwing _next = new(secondsBetweenSwings: 1, earlyClickSeconds: 0.3f);

    [Fact]
    public void One_click_makes_one_Swing_at_once()
    {
        _next.ClickIfNotTooEarly();

        Assert.NotNull(_next.StartIfClicked(Frame));
        Assert.Empty(SwingsIn(3));
    }

    [Fact]
    public void However_fast_the_clicks_there_is_one_Swing_a_second()
    {
        var swings = SwingsIn(2.5f, clicksInEveryFrame: true);

        Assert.Equal(3, swings.Count);
    }

    [Fact]
    public void A_click_a_little_too_early_makes_a_Swing_as_soon_as_possible()
    {
        SwingOnce();
        Assert.Empty(SwingsIn(0.8f));

        _next.ClickIfNotTooEarly();

        Assert.Empty(SwingsIn(0.15f));
        Assert.Single(SwingsIn(0.1f));
    }

    [Fact]
    public void A_click_far_too_early_does_not_count()
    {
        SwingOnce();
        Assert.Empty(SwingsIn(0.6f));

        _next.ClickIfNotTooEarly();

        Assert.Empty(SwingsIn(3));
    }

    [Fact]
    public void An_early_click_that_is_forgotten_makes_no_Swing()
    {
        SwingOnce();
        Assert.Empty(SwingsIn(0.8f));
        _next.ClickIfNotTooEarly();

        _next.ForgetClick();

        Assert.Empty(SwingsIn(3));
    }

    [Fact]
    public void Each_Swing_comes_from_the_other_side_than_the_last_one()
    {
        var swings = SwingsIn(3.5f, clicksInEveryFrame: true);

        Assert.Equal([SwingSide.Right, SwingSide.Left, SwingSide.Right, SwingSide.Left], swings);
    }

    [Fact]
    public void After_a_Swing_that_was_stopped_the_next_one_comes_from_the_same_side()
    {
        var sides = new List<SwingSide>();
        foreach (var isStopped in new[] { true, true, false, true, false })
        {
            _next.ClickIfNotTooEarly();
            sides.Add(SwingsIn(1.05f).Single());
            if (isStopped)
            {
                _next.ComeFromSameSide();
            }
        }

        Assert.Equal([SwingSide.Right, SwingSide.Right, SwingSide.Right, SwingSide.Left, SwingSide.Left], sides);
    }

    private void SwingOnce()
    {
        _next.ClickIfNotTooEarly();
        Assert.NotNull(_next.StartIfClicked(Frame));
    }

    private List<SwingSide> SwingsIn(float seconds, bool clicksInEveryFrame = false)
    {
        var swings = new List<SwingSide>();
        for (var passed = 0f; passed < seconds; passed += Frame)
        {
            if (clicksInEveryFrame)
            {
                _next.ClickIfNotTooEarly();
            }

            if (_next.StartIfClicked(Frame) is { } side)
            {
                swings.Add(side);
            }
        }

        return swings;
    }
}
