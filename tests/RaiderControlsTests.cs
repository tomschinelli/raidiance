using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class RaiderControlsTests
{
    private const long Owner = 7;
    private const long SomeoneElse = 8;

    private readonly RaiderHealth _health = new();
    private readonly Reviving _reviving = new();
    private readonly RaiderControls _controls;

    public RaiderControlsTests() => _controls = new RaiderControls(Owner, _health, _reviving);

    [Fact]
    public void A_Raider_stands_still_until_steered()
    {
        Assert.Equal(Vector2.Zero, _controls.Velocity);
    }

    [Fact]
    public void Its_own_player_moves_and_aims_it()
    {
        _controls.Steer(Owner, Vector2.Right, aim: 1.5f, triggerHeld: false);

        Assert.Equal(new Vector2(240, 0), _controls.Velocity);
        Assert.Equal(1.5f, _controls.Aim);
    }

    [Fact]
    public void Input_from_anyone_else_is_ignored()
    {
        _controls.Steer(Owner, Vector2.Right, aim: 1.5f, triggerHeld: false);

        _controls.Steer(SomeoneElse, Vector2.Left, aim: 3f, triggerHeld: false);

        Assert.Equal(new Vector2(240, 0), _controls.Velocity);
        Assert.Equal(1.5f, _controls.Aim);
    }

    [Fact]
    public void Its_own_player_holds_the_trigger()
    {
        _controls.Steer(Owner, Vector2.Zero, aim: 0, triggerHeld: true);

        Assert.True(_controls.TriggerHeld);
    }

    [Fact]
    public void No_one_else_can_pull_the_trigger()
    {
        _controls.Steer(SomeoneElse, Vector2.Zero, aim: 0, triggerHeld: true);

        Assert.False(_controls.TriggerHeld);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(50, 0)]
    public void No_input_moves_it_faster_than_walking_straight(float x, float y)
    {
        _controls.Steer(Owner, new Vector2(x, y), aim: 0, triggerHeld: false);

        Assert.Equal(240, _controls.Velocity.Length(), tolerance: 0.01f);
    }

    [Theory]
    [InlineData(float.NaN, 0, 0)]
    [InlineData(0, float.PositiveInfinity, 0)]
    [InlineData(0, 0, float.NaN)]
    public void Input_that_is_not_a_number_is_ignored(float x, float y, float aim)
    {
        _controls.Steer(Owner, Vector2.Right, aim: 1.5f, triggerHeld: false);

        _controls.Steer(Owner, new Vector2(x, y), aim, triggerHeld: false);

        Assert.Equal(new Vector2(240, 0), _controls.Velocity);
        Assert.Equal(1.5f, _controls.Aim);
    }

    [Fact]
    public void Its_own_player_uses_what_is_in_reach()
    {
        Assert.True(_controls.MayUse(Owner));
    }

    [Fact]
    public void No_one_else_can_use_things_for_it()
    {
        Assert.False(_controls.MayUse(SomeoneElse));
    }

    [Fact]
    public void A_Downed_Raider_stops_and_can_no_longer_move_or_act()
    {
        _controls.Steer(Owner, Vector2.Right, aim: 0, triggerHeld: true);

        _health.Set(0);

        Assert.Equal(Vector2.Zero, _controls.Velocity);
        Assert.False(_controls.TriggerHeld);
        Assert.False(_controls.MayUse(Owner));

        _controls.Steer(Owner, Vector2.Left, aim: 0, triggerHeld: true);

        Assert.Equal(Vector2.Zero, _controls.Velocity);
        Assert.False(_controls.TriggerHeld);
    }

    [Fact]
    public void A_Downed_Raider_can_still_look_around()
    {
        _health.Set(0);

        _controls.Steer(Owner, Vector2.Zero, aim: 1.5f, triggerHeld: false);

        Assert.Equal(1.5f, _controls.Aim);
    }

    [Fact]
    public void A_Raider_who_revives_another_can_neither_move_nor_act_but_look_around()
    {
        _reviving.Begin(new TestCharacter { IsDowned = true });

        _controls.Steer(Owner, Vector2.Right, aim: 1.5f, triggerHeld: true);

        Assert.Equal(Vector2.Zero, _controls.Velocity);
        Assert.False(_controls.TriggerHeld);
        Assert.False(_controls.MayUse(Owner));
        Assert.Equal(1.5f, _controls.Aim);

        _reviving.Cancel();

        Assert.Equal(new Vector2(240, 0), _controls.Velocity);
        Assert.True(_controls.TriggerHeld);
        Assert.True(_controls.MayUse(Owner));
    }

    [Fact]
    public void A_Raider_whose_player_falls_silent_stops_and_releases_the_trigger()
    {
        _controls.Steer(Owner, Vector2.Right, aim: 1.5f, triggerHeld: true);

        _controls.Tick(0.6f);

        Assert.Equal(Vector2.Zero, _controls.Velocity);
        Assert.False(_controls.TriggerHeld);
        Assert.Equal(1.5f, _controls.Aim);
    }

    [Fact]
    public void Input_that_comes_only_10_times_a_second_keeps_it_going()
    {
        for (var frame = 0; frame < 20; frame++)
        {
            _controls.Steer(Owner, Vector2.Right, aim: 0, triggerHeld: true);
            // Two frames without input, as when a message gets lost.
            _controls.Tick(0.2f);

            Assert.Equal(new Vector2(240, 0), _controls.Velocity);
            Assert.True(_controls.TriggerHeld);
        }
    }

    [Fact]
    public void It_goes_on_when_its_player_is_heard_again()
    {
        _controls.Steer(Owner, Vector2.Right, aim: 0, triggerHeld: true);
        _controls.Tick(3);

        _controls.Steer(SomeoneElse, Vector2.Right, aim: 0, triggerHeld: true);
        Assert.Equal(Vector2.Zero, _controls.Velocity);

        _controls.Steer(Owner, Vector2.Left, aim: 0, triggerHeld: true);
        Assert.Equal(new Vector2(-240, 0), _controls.Velocity);
        Assert.True(_controls.TriggerHeld);
    }

    [Fact]
    public void Only_its_own_player_lets_go_of_E()
    {
        Assert.True(_controls.IsOwner(Owner));
        Assert.False(_controls.IsOwner(SomeoneElse));
    }
}
