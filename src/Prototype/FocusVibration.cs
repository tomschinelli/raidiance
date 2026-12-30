using Godot;

namespace Raidiance.Prototype;

/// <summary>PROTOTYPE. Makes the joypad of the player at this computer vibrate softly while they Focus.</summary>
/// <remarks>
/// It asks for a short vibration again and again. So it ends by itself, whatever ends the Focusing.
/// </remarks>
public sealed class FocusVibration
{
    private const float WeakMotor = 0.25f;
    private const float StrongMotor = 0.08f;
    private const float RenewEverySeconds = 0.2f;

    // A little longer, so that there is no gap.
    private const float LastsSeconds = 0.3f;

    private float _untilRenewed;
    private int? _vibrating;

    /// <summary>For each frame.</summary>
    /// <param name="joypad">The one that the player uses, or nothing.</param>
    public void ContinueWhile(bool focuses, int? joypad, float seconds)
    {
        _untilRenewed -= seconds;
        if (focuses && joypad is { } device)
        {
            if (_untilRenewed <= 0)
            {
                _untilRenewed = RenewEverySeconds;
                _vibrating = device;
                Input.StartJoyVibration(device, WeakMotor, StrongMotor, LastsSeconds);
            }
        }
        else if (_vibrating is { } last)
        {
            _vibrating = null;
            _untilRenewed = 0;
            Input.StopJoyVibration(last);
        }
    }

    /// <summary>A stronger vibration has just begun, which this one must not cut short.</summary>
    public void MakeWayFor(float seconds)
    {
        _vibrating = null;
        _untilRenewed = seconds;
    }
}
