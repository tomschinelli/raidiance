using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Knows which device the player at this computer used last: mouse and keyboard, or a controller. The prompts show the
/// buttons of that device, and only a controller used last vibrates. It is mouse and keyboard at first.
/// </summary>
/// <remarks>
/// This is not <see cref="Aiming"/>: a button of the controller changes the prompts, but does not turn the Raider.
/// <see cref="RaiderPlayerController"/> tells it only what a real device does. An input action without a
/// device changes nothing.
/// </remarks>
/// <param name="walkDeadZone">How far the left stick or a trigger must move to count, from 0 to 1.</param>
/// <param name="aimDeadZone">The same for the right stick.</param>
public sealed class DeviceUsedLast(float walkDeadZone, float aimDeadZone)
{
    /// <summary>The device number of the controller, or nothing while it is mouse and keyboard.</summary>
    public int? Controller { get; private set; }

    public void UseController(int device) => Controller = device;

    public void UseControllerIfTilted(int device, JoyAxis axis, float value)
    {
        var deadZone = axis is JoyAxis.RightX or JoyAxis.RightY ? aimDeadZone : walkDeadZone;
        if (Mathf.Abs(value) > deadZone)
        {
            UseController(device);
        }
    }

    public void UseMouseAndKeyboard() => Controller = null;

    public void UseMouseAndKeyboardIfMouseMoved(Vector2 movement)
    {
        // Godot may send a mouse motion without movement by itself.
        if (movement != Vector2.Zero)
        {
            UseMouseAndKeyboard();
        }
    }

    /// <summary>For a controller that is unplugged.</summary>
    public void ForgetControllerIfUsedLast(int device)
    {
        if (device == Controller)
        {
            UseMouseAndKeyboard();
        }
    }
}
