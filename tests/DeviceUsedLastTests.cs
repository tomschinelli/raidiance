using Godot;
using Raidiance.Raiders;

namespace Raidiance.Tests;

public class DeviceUsedLastTests
{
    private readonly DeviceUsedLast _device = new(walkDeadZone: 0.2f, aimDeadZone: 0.5f);

    [Fact]
    public void It_is_mouse_and_keyboard_at_first()
    {
        Assert.Null(_device.Joypad);
    }

    [Fact]
    public void A_button_of_the_joypad_takes_over()
    {
        _device.UseJoypad(1);

        Assert.Equal(1, _device.Joypad);
    }

    [Fact]
    public void A_stick_outside_its_dead_zone_takes_over()
    {
        _device.UseJoypadIfTilted(1, JoyAxis.LeftX, -0.3f);

        Assert.Equal(1, _device.Joypad);
    }

    [Theory]
    [InlineData(JoyAxis.LeftY, 0.1f)]
    [InlineData(JoyAxis.RightX, 0.4f)]
    public void A_stick_at_rest_does_not_take_over(JoyAxis axis, float value)
    {
        _device.UseJoypadIfTilted(1, axis, value);

        Assert.Null(_device.Joypad);
    }

    [Fact]
    public void A_key_or_a_click_takes_over_again()
    {
        _device.UseJoypad(1);

        _device.UseMouseAndKeyboard();

        Assert.Null(_device.Joypad);
    }

    [Fact]
    public void Moving_the_mouse_takes_over_again()
    {
        _device.UseJoypad(1);

        _device.UseMouseAndKeyboardIfMouseMoved(new Vector2(2, 0));

        Assert.Null(_device.Joypad);
    }

    [Fact]
    public void A_mouse_event_without_movement_changes_nothing()
    {
        _device.UseJoypad(1);

        _device.UseMouseAndKeyboardIfMouseMoved(Vector2.Zero);

        Assert.Equal(1, _device.Joypad);
    }

    [Fact]
    public void Unplugging_the_joypad_makes_it_mouse_and_keyboard()
    {
        _device.UseJoypad(1);

        _device.ForgetJoypadIfUsedLast(1);

        Assert.Null(_device.Joypad);
    }

    [Fact]
    public void Unplugging_another_joypad_changes_nothing()
    {
        _device.UseJoypad(1);

        _device.ForgetJoypadIfUsedLast(0);

        Assert.Equal(1, _device.Joypad);
    }
}
