using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Decides what aims for the player at this computer: the mouse, or the right stick of a controller. The mouse aims
/// first. The stick takes the aim when the player tilts it, and the mouse takes it back when it moves.
/// </summary>
/// <remarks>
/// <see cref="RaiderPlayerController"/> tells it about the mouse and the stick in each frame, and turns the
/// Raider and the <see cref="Crosshair"/>. Other buttons of the controller do not change what aims.
/// </remarks>
/// <param name="stickDeadZone">How far the player must tilt the stick, from 0 to 1.</param>
public sealed class Aiming(float stickDeadZone)
{
    private Vector2? _mousePosition;

    /// <summary>
    /// The last direction of the stick, with a length of 1. It stays when the stick lets go. Nothing while the mouse aims.
    /// </summary>
    public Vector2? StickDirection { get; private set; }

    public void FollowMouseIfMoved(Vector2 position)
    {
        // Where the mouse is at first is no movement.
        var hasMoved = _mousePosition is { } last && position != last;
        _mousePosition = position;
        if (hasMoved)
        {
            StickDirection = null;
        }
    }

    public void FollowStickIfTilted(Vector2 tilt)
    {
        if (tilt.Length() > stickDeadZone)
        {
            StickDirection = tilt.Normalized();
        }
    }

    /// <summary>For when the controller is unplugged.</summary>
    public void ForgetStick() => StickDirection = null;
}
