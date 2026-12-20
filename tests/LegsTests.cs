using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class LegsTests
{
    private const float AimingUp = -Mathf.Pi / 2;

    [Fact]
    public void Walking_legs_turn_towards_the_movement_whatever_the_aim()
    {
        Assert.Equal(Mathf.Pi / 2, Legs.Direction(velocity: new Vector2(0, 240), AimingUp), tolerance: 0.001f);
    }

    [Fact]
    public void Standing_legs_turn_towards_the_aim()
    {
        Assert.Equal(AimingUp, Legs.Direction(velocity: Vector2.Zero, AimingUp));
    }

    [Fact]
    public void Legs_stand_while_a_wall_stops_the_Raider()
    {
        Assert.False(Legs.IsWalking(new Vector2(0.02f, 0)));
    }
}
