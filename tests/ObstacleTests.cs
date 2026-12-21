using Godot;
using Raidiance.Sight;

namespace Raidiance.Tests;

public class ObstacleTests
{
    /// <summary>With corners 10 away from the origin on each axis, so that its sides are slanted.</summary>
    private static readonly Obstacle Turned = Shaped([new(10, 0), new(0, 10), new(-10, 0), new(0, -10)], radius: 0);

    private static readonly Obstacle Round = Shaped([Vector2.Zero], radius: 10);

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(14, 0, true)]
    [InlineData(16, 0, false)]
    // The slanted side is 7.1 away from the origin, and this is 14.1 away.
    [InlineData(10, 10, false)]
    [InlineData(8, 8, true)]
    public void A_turned_box_is_within_5_of(float x, float y, bool expected) =>
        Assert.Equal(expected, Turned.IsWithin(new Vector2(x, y), 5));

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(14, 0, true)]
    [InlineData(16, 0, false)]
    [InlineData(10, 10, true)]
    [InlineData(11, 11, false)]
    public void A_circle_is_within_5_of(float x, float y, bool expected) =>
        Assert.Equal(expected, Round.IsWithin(new Vector2(x, y), 5));

    [Theory]
    // Past the corner on the right, or the side of the circle there, which are both 10 away from the origin.
    [InlineData(14, -50, 14, 50, true)]
    [InlineData(16, -50, 16, 50, false)]
    // Right through, with both ends far away.
    [InlineData(-50, 0, 50, 0, true)]
    // Stops short of it.
    [InlineData(-50, 0, -16, 0, false)]
    [InlineData(-50, 0, -14, 0, true)]
    public void A_line_comes_within_5_of_both(float fromX, float fromY, float toX, float toY, bool expected)
    {
        Assert.Equal(expected, Turned.IsWithin(new Vector2(fromX, fromY), new Vector2(toX, toY), 5));
        Assert.Equal(expected, Round.IsWithin(new Vector2(fromX, fromY), new Vector2(toX, toY), 5));
    }

    [Theory]
    [InlineData(-20, 0, 20, 0, true)]
    [InlineData(-20, 0, -11, 0, false)]
    // Ends or starts inside.
    [InlineData(-20, 0, 0, 0, true)]
    [InlineData(0, 0, 20, 0, false)]
    public void Both_block_what_goes_through_them(float fromX, float fromY, float toX, float toY, bool expected)
    {
        Assert.Equal(expected, Turned.IsBetween(new Vector2(fromX, fromY), new Vector2(toX, toY)));
        Assert.Equal(expected, Round.IsBetween(new Vector2(fromX, fromY), new Vector2(toX, toY)));
    }

    [Fact]
    public void What_passes_the_origin_at_8_misses_the_slanted_side_but_not_the_circle()
    {
        var (from, to) = (new Vector2(20, -8), new Vector2(-8, 20));

        Assert.False(Turned.IsBetween(from, to));
        Assert.True(Round.IsBetween(from, to));
    }

    [Fact]
    public void It_is_the_same_only_until_it_moves()
    {
        Assert.Equal(Round, Shaped([Vector2.Zero], radius: 10));
        Assert.NotEqual(Round, Shaped([Vector2.Right], radius: 10));
    }

    private static Obstacle Shaped(Vector2[] corners, float radius) =>
        new(corners, radius, isInTheWay: true, castsShadow: true);
}
