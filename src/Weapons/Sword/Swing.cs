using Godot;

namespace Raidiance.Weapons;

/// <summary>
/// One attack with a <see cref="Sword"/>. It calculates where the blade is on its way from one side of the Raider to the
/// other, and when the attack is over.
/// </summary>
/// <remarks>
/// Each computer has its own, for each Swing that it shows. The angle of the blade is relative to the aim. Thus, the
/// blade follows the aim of the Raider during the Swing.
/// </remarks>
public sealed class Swing(SwingSide side, float seconds, float widthInDegrees)
{
    private float _secondsUnderWay;

    public SwingSide Side => side;

    public bool IsOver => _secondsUnderWay >= seconds;

    /// <summary>How far to the right of the aim the blade is, in radians.</summary>
    public float BladeAngle
    {
        get
        {
            var halfWidth = Mathf.DegToRad(widthInDegrees) / 2;
            var from = side is SwingSide.Right ? halfWidth : -halfWidth;
            return Mathf.Lerp(from, -from, Mathf.Min(_secondsUnderWay / seconds, 1));
        }
    }

    public void Continue(float seconds) => _secondsUnderWay += seconds;
}

/// <summary>
/// The side of the Raider from which a <see cref="Swing"/> comes, as the Raider sees it.
/// </summary>
/// <remarks>
/// The message about a Swing contains it as a number. Thus, all players see the Swing from the same side.
/// </remarks>
public enum SwingSide
{
    Right,
    Left,
}
