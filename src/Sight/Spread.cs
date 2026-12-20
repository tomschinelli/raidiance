using Godot;

namespace Raidiance.Sight;

/// <summary>Which way a Light Source's Light goes: all round, or a cone facing one way.</summary>
/// <param name="Facing">The direction the cone points in, in radians; all round has none that matters.</param>
/// <param name="WidthInDegrees">How wide it is, with the facing in the middle; 360 or more is all round.</param>
public readonly record struct Spread(float Facing, float WidthInDegrees)
{
    public static Spread AllRound => new(0, 360);

    public bool IsAllRound => WidthInDegrees >= 360;

    /// <summary>From the facing out to either side, in radians.</summary>
    public float HalfWidth => Mathf.DegToRad(WidthInDegrees / 2);

    /// <summary>Whether Light goes in this direction.</summary>
    public bool Covers(Vector2 direction) =>
        IsAllRound || Mathf.Abs(Vector2.FromAngle(Facing).AngleTo(direction)) <= HalfWidth;
}
