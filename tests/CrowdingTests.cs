using Godot;
using Raidiance.Enemies;
using Raidiance.Raiders;
using Raidiance.Shared;

namespace Raidiance.Tests;

public class CrowdingTests
{
    [Fact]
    public void Enemies_too_close_together_are_pushed_apart()
    {
        var push = Crowding.PushApart(Vector2.Zero, [At(tiles: 0.5f)]);

        Assert.True(push.X < 0);
        Assert.Equal(0, push.Y);
    }

    [Fact]
    public void The_closer_the_stronger_but_always_gently()
    {
        var close = Crowding.PushApart(Vector2.Zero, [At(tiles: 0.1f)]).Length();
        var further = Crowding.PushApart(Vector2.Zero, [At(tiles: 0.8f)]).Length();

        Assert.True(close > further);
        Assert.InRange(close, 1, Tiles.ToPixels(RaiderControls.TilesPerSecond) / 2);
    }

    [Fact]
    public void A_whole_crowd_pushes_no_harder_than_gently()
    {
        var push = Crowding.PushApart(Vector2.Zero, Enumerable.Repeat(At(tiles: 0.1f), 10));

        Assert.InRange(push.Length(), 1, Tiles.ToPixels(RaiderControls.TilesPerSecond) / 2);
    }

    [Fact]
    public void Enemies_with_room_between_them_leave_each_other_alone()
    {
        Assert.Equal(Vector2.Zero, Crowding.PushApart(Vector2.Zero, [At(tiles: 2)]));
    }

    private static Vector2 At(float tiles) => new(Tiles.ToPixels(tiles), 0);
}
