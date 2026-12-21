using Godot;

namespace Raidiance.Sight;

/// <summary>
/// Draws the outline of a <see cref="Spread"/>: a ring, or a cone. The editor and the debug view use it. Players do not
/// see it.
/// </summary>
public static class SpreadOutline
{
    /// <summary>A ring for all round, or the two sides and the arc of a cone.</summary>
    public static void DrawSpreadOutline(this CanvasItem canvas, Vector2 centre, Spread spread, float radius, Color color)
    {
        if (spread.IsAllRound)
        {
            canvas.DrawArc(centre, radius, 0, Mathf.Tau, pointCount: 48, color);
            return;
        }

        var (from, to) = (spread.Facing - spread.HalfWidth, spread.Facing + spread.HalfWidth);
        canvas.DrawArc(centre, radius, from, to, pointCount: 32, color);
        canvas.DrawLine(centre, centre + Vector2.FromAngle(from) * radius, color);
        canvas.DrawLine(centre, centre + Vector2.FromAngle(to) * radius, color);
    }
}
