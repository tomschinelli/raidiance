using System.Collections.Generic;
using Godot;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// The way of the blade in one frame of a <see cref="Swing"/>. It decides which Enemy the blade touches first on that
/// way. An Enemy behind a wall is protected, so the blade goes past it.
/// </summary>
/// <param name="Middle">Of the Raider, which the blade goes around.</param>
/// <param name="From">Where the blade pointed before, in radians.</param>
/// <param name="Turn">How far it turned since then, in radians. Positive is clockwise.</param>
/// <param name="Reach">In pixels, from the middle of the Raider.</param>
/// <param name="Surroundings">Tells where the walls are.</param>
public readonly record struct BladeSweep(
    Vector2 Middle, float From, float Turn, float Reach, ISurroundings Surroundings)
{
    public IAttackable? FirstTouched(IEnumerable<IAttackable> enemies)
    {
        IAttackable? first = null;
        var leastTurn = float.PositiveInfinity;
        foreach (var enemy in enemies)
        {
            if (CanTouch(enemy) && TurnUntilTouching(enemy) is { } turn && turn < leastTurn)
            {
                (first, leastTurn) = (enemy, turn);
            }
        }

        return first;
    }

    /// <summary>To either side of its middle, in radians, as the Raider sees it.</summary>
    public static float HalfWidthOf(IAttackable enemy, Vector2 middle) =>
        Mathf.Asin(Mathf.Min(1, enemy.BodyRadius / middle.DistanceTo(enemy.ShownPosition)));

    // --- Helpers ---

    /// <summary>Whether the blade could touch it if it pointed there.</summary>
    private bool CanTouch(IAttackable enemy) =>
        Middle.DistanceTo(enemy.ShownPosition) - enemy.BodyRadius <= Reach && !IsProtected(enemy);

    private bool IsProtected(IAttackable enemy) => Surroundings.IsLineOfSightBlocked(Middle, enemy.ShownPosition);

    /// <summary>Less than zero if the blade was in it already, and nothing if it is not on the way.</summary>
    private float? TurnUntilTouching(IAttackable enemy)
    {
        var turnToMiddle = Mathf.AngleDifference(From, Middle.AngleToPoint(enemy.ShownPosition)) * (Turn < 0 ? -1 : 1);
        var halfWidth = HalfWidthOf(enemy, Middle);
        var isOnTheWay = turnToMiddle + halfWidth >= 0 && turnToMiddle - halfWidth <= Mathf.Abs(Turn);
        return isOnTheWay ? turnToMiddle - halfWidth : null;
    }
}
