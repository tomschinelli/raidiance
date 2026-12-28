using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class DeviceUsedLastTests
{
    private readonly DeviceUsedLast _device = new(walkDeadZone: 0.2f, aimDeadZone: 0.5f);

    [Fact]
    public void It_is_mouse_and_keyboard_at_first()
    {
        Assert.Null(_device.Controller);
    }

    [Fact]
    public void A_button_of_the_controller_takes_over()
    {
        _device.UseController(1);

        Assert.Equal(1, _device.Controller);
    }

    [Fact]
    public void A_stick_outside_its_dead_zone_takes_over()
    {
        _device.UseControllerIfTilted(1, JoyAxis.LeftX, -0.3f);

        Assert.Equal(1, _device.Controller);
    }

    [Theory]
    [InlineData(JoyAxis.LeftY, 0.1f)]
    [InlineData(JoyAxis.RightX, 0.4f)]
    public void A_stick_at_rest_does_not_take_over(JoyAxis axis, float value)
    {
        _device.UseControllerIfTilted(1, axis, value);

        Assert.Null(_device.Controller);
    }

    [Fact]
    public void A_key_or_a_click_takes_over_again()
    {
        _device.UseController(1);

        _device.UseMouseAndKeyboard();

        Assert.Null(_device.Controller);
    }

    [Fact]
    public void Moving_the_mouse_takes_over_again()
    {
        _device.UseController(1);

        _device.UseMouseAndKeyboardIfMouseMoved(new Vector2(2, 0));

        Assert.Null(_device.Controller);
    }

    [Fact]
    public void A_mouse_event_without_movement_changes_nothing()
    {
        _device.UseController(1);

        _device.UseMouseAndKeyboardIfMouseMoved(Vector2.Zero);

        Assert.Equal(1, _device.Controller);
    }

    [Fact]
    public void Unplugging_the_controller_makes_it_mouse_and_keyboard()
    {
        _device.UseController(1);

        _device.ForgetControllerIfUnplugged(1);

        Assert.Null(_device.Controller);
    }

    [Fact]
    public void Unplugging_another_controller_changes_nothing()
    {
        _device.UseController(1);

        _device.ForgetControllerIfUnplugged(0);

        Assert.Equal(1, _device.Controller);
    }
}
