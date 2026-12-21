using System;
using System.Linq;
using Godot;

namespace Raidiance.Sight;

/// <summary>
/// The outline of an object that blocks movement or Light, such as a wall or a crate. It tells if a line or a circle
/// touches the object.
/// </summary>
/// <remarks>
/// <para>The search for a path examines many spots at the same time. The physics of Godot is too slow for that, so this
/// class does the calculation. It is a copy and does not follow the object if the object moves.</para>
/// <para><see cref="Levels.LevelSurroundings"/> makes the obstacles, and <see cref="Enemies.Ground"/> uses them.</para>
/// </remarks>
/// <param name="corners">Of a shape without dents, in order; a circle has only its centre.</param>
/// <param name="radius">Of a circle, zero for any other shape.</param>
public sealed class Obstacle(Vector2[] corners, float radius, bool isInTheWay, bool castsShadow) : IEquatable<Obstacle>
{
    private readonly Vector2[] _corners = corners;
    private readonly float _radius = radius;
    private readonly Vector2 _topLeft = corners.Aggregate((one, other) => one.Min(other)) - Vector2.One * radius;
    private readonly Vector2 _bottomRight = corners.Aggregate((one, other) => one.Max(other)) + Vector2.One * radius;

    /// <summary>Whether no one can walk through it.</summary>
    public bool IsInTheWay => isInTheWay;

    public bool CastsShadow => castsShadow;

    /// <summary>Whether a circle around this spot touches it.</summary>
    public bool IsWithin(Vector2 spot, float distance) => IsWithin(spot, spot, distance);

    /// <summary>Whether a circle that moves in a straight line from one spot to the other touches it on the way.</summary>
    public bool IsWithin(Vector2 from, Vector2 to, float distance)
    {
        if (Mathf.Max(from.X, to.X) < _topLeft.X - distance || Mathf.Min(from.X, to.X) > _bottomRight.X + distance
            || Mathf.Max(from.Y, to.Y) < _topLeft.Y - distance || Mathf.Min(from.Y, to.Y) > _bottomRight.Y + distance)
        {
            return false;
        }

        if (_corners.Length > 1 && Crosses(from, to))
        {
            return true;
        }

        for (var number = 0; number < _corners.Length; number++)
        {
            // Two lines that do not cross are closest at an end of one of them.
            var (start, end) = Side(number);
            var closest = Mathf.Min(DistanceToLine(start, from, to),
                Mathf.Min(DistanceToLine(from, start, end), DistanceToLine(to, start, end)));
            if (closest < distance + _radius)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether it is between the two. As for Godot's rays, not if <paramref name="from"/> is inside it.</summary>
    public bool IsBetween(Vector2 from, Vector2 to)
    {
        if (Mathf.Max(from.X, to.X) < _topLeft.X || Mathf.Min(from.X, to.X) > _bottomRight.X
            || Mathf.Max(from.Y, to.Y) < _topLeft.Y || Mathf.Min(from.Y, to.Y) > _bottomRight.Y)
        {
            return false;
        }

        return _corners.Length == 1
            ? DistanceToLine(_corners[0], from, to) < _radius && from.DistanceTo(_corners[0]) >= _radius
            : Crosses(from, to) && !Crosses(from, from);
    }

    public bool Equals(Obstacle? other) =>
        other is not null
        && IsInTheWay == other.IsInTheWay
        && CastsShadow == other.CastsShadow
        && _radius == other._radius
        && _corners.AsSpan().SequenceEqual(other._corners);

    public override bool Equals(object? obj) => Equals(obj as Obstacle);

    public override int GetHashCode() => HashCode.Combine(_topLeft, _bottomRight, IsInTheWay, CastsShadow);

    private (Vector2 From, Vector2 To) Side(int number) => (_corners[number], _corners[(number + 1) % _corners.Length]);

    // Cuts off what lies outside of each side in turn; something is left if the line goes through.
    private bool Crosses(Vector2 from, Vector2 to)
    {
        var (enters, leaves) = (0f, 1f);
        var middle = (_topLeft + _bottomRight) / 2;
        for (var number = 0; number < _corners.Length; number++)
        {
            var (start, end) = Side(number);
            var outwards = (end - start).Orthogonal();
            outwards = outwards.Dot(middle - start) > 0 ? -outwards : outwards;
            var (fromOutside, toOutside) = (outwards.Dot(from - start), outwards.Dot(to - start));
            if (fromOutside >= 0 && toOutside >= 0)
            {
                return false;
            }

            if (fromOutside < 0 && toOutside < 0)
            {
                continue;
            }

            var crossing = fromOutside / (fromOutside - toOutside);
            (enters, leaves) = fromOutside > 0 ? (Mathf.Max(enters, crossing), leaves) : (enters, Mathf.Min(leaves, crossing));
        }

        return enters < leaves;
    }

    private static float DistanceToLine(Vector2 spot, Vector2 from, Vector2 to)
    {
        var way = to - from;
        var length = way.LengthSquared();
        var along = length > 0 ? Mathf.Clamp((spot - from).Dot(way) / length, 0, 1) : 0;
        return spot.DistanceTo(from + way * along);
    }
}
