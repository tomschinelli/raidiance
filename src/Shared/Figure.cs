using Godot;

namespace Raidiance.Shared;

/// <summary>
/// The part of a character that the players see. Its position can be a small distance from the body, because the figure
/// follows the body smoothly.
/// </summary>
/// <remarks>
/// <para>The body tells its figure in each frame where to go. <see cref="Enemies.Enemy"/> uses this class as it is.
/// <see cref="Raiders.RaiderFigure"/> adds what only a Raider has.</para>
/// <para><see cref="Smoothing"/> calculates how fast the figure follows.</para>
/// </remarks>
public partial class Figure : Node2D
{
    /// <summary>Kept apart from the node's own position, which moves along with the body.</summary>
    public Vector2 ShownPosition { get; private set; }

    /// <summary>In radians.</summary>
    public float ShownAim { get; private set; }

    /// <summary>Puts it there at once.</summary>
    public void ShowAt(Vector2 position, float aim)
    {
        ShownPosition = position;
        ShownAim = aim;
        GlobalPosition = position;
        Face(aim);
    }

    /// <summary>For each frame: brings it closer to where the host has the body.</summary>
    public void GlideTo(Vector2 position, float aim, float seconds) =>
        ShowAt(Smoothing.Position(ShownPosition, position, seconds), Smoothing.Angle(ShownAim, aim, seconds));

    protected virtual void Face(float aim) => GlobalRotation = aim;
}
