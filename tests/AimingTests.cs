using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class AimingTests
{
    private readonly Aiming _aiming = new(stickDeadZone: 0.5f);

    [Fact]
    public void The_mouse_aims_at_first()
    {
        _aiming.FollowMouseIfMoved(new Vector2(100, 100));

        Assert.Null(_aiming.StickDirection);
    }

    [Fact]
    public void The_stick_takes_over_the_aim()
    {
        _aiming.FollowStickIfTilted(new Vector2(0, -0.8f));

        Assert.Equal(Vector2.Up, _aiming.StickDirection);
    }

    [Fact]
    public void A_stick_at_rest_never_takes_over()
    {
        _aiming.FollowStickIfTilted(new Vector2(0.3f, 0.3f));

        Assert.Null(_aiming.StickDirection);
    }

    [Fact]
    public void The_last_direction_stays_when_the_stick_lets_go()
    {
        _aiming.FollowStickIfTilted(Vector2.Left);

        _aiming.FollowStickIfTilted(new Vector2(0.1f, 0));

        Assert.Equal(Vector2.Left, _aiming.StickDirection);
    }

    [Fact]
    public void Moving_the_mouse_takes_the_aim_back()
    {
        _aiming.FollowMouseIfMoved(new Vector2(100, 100));
        _aiming.FollowStickIfTilted(Vector2.Left);

        _aiming.FollowMouseIfMoved(new Vector2(101, 100));

        Assert.Null(_aiming.StickDirection);
    }

    [Fact]
    public void A_mouse_that_lies_still_does_not_take_the_aim_back()
    {
        _aiming.FollowMouseIfMoved(new Vector2(100, 100));
        _aiming.FollowStickIfTilted(Vector2.Left);

        _aiming.FollowMouseIfMoved(new Vector2(100, 100));

        Assert.Equal(Vector2.Left, _aiming.StickDirection);
    }

    [Fact]
    public void The_mouse_aims_after_the_controller_is_unplugged()
    {
        _aiming.FollowStickIfTilted(Vector2.Left);

        _aiming.ForgetStick();

        Assert.Null(_aiming.StickDirection);
    }
}
