using System.Collections.Generic;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// One attack with a <see cref="Sword"/>. It calculates where the blade is on its way from one side of the Raider to the
/// other, which Enemy stops it, and when the attack is over.
/// </summary>
/// <remarks>
/// <para>Each computer has its own, for each Swing that it shows. Only the computer of the player who attacks gives it
/// the Enemies. The other computers get a message, and then use <see cref="StopAt"/>.</para>
/// <para>The blade follows the aim of the Raider until it touches an Enemy.</para>
/// </remarks>
public sealed class Swing(SwingSide side, ISwingNumbers numbers, float aim)
{
    // How far the blade stops inside an Enemy: 0 is at its edge, and 1 is at its middle.
    private const float SinksIn = 0.7f;

    private float _secondsUnderWay;
    private float _secondsSinceContact;

    public SwingSide Side => side;

    /// <summary>The Enemy that stopped the blade, if there is one.</summary>
    public IAttackable? StoppedBy { get; private set; }

    public bool IsOver => StoppedBy is null
        ? _secondsUnderWay >= numbers.SwingSeconds
        : _secondsSinceContact >= numbers.StopSeconds + numbers.PullOutSeconds;

    /// <summary>The middle of the Swing, in radians: where the Raider aims, or aimed at the contact.</summary>
    public float Aim { get; private set; } = aim;

    /// <summary>How far to the right of <see cref="Aim"/> the blade is now, in radians.</summary>
    public float BladeAngle { get; private set; } = StartAngle(side, numbers);

    /// <summary>Where the blade points now, in radians. All that shows the blade goes by this.</summary>
    public float BladeDirection => Aim + BladeAngle;

    /// <summary>How far the blade has come, in radians. Less than zero if it goes to the left.</summary>
    public float SweptAngle => BladeAngle - StartAngle(side, numbers);

    /// <summary>How far the blade is pulled out of the Enemy that stopped it, from 0 to 1.</summary>
    public float PulledOut =>
        Mathf.Clamp((_secondsSinceContact - numbers.StopSeconds) / numbers.PullOutSeconds, 0, 1);

    /// <summary>For each frame. Returns the Enemy if the blade touches one now, which stops it.</summary>
    /// <param name="middle">Of the Raider, which the blade goes around.</param>
    /// <param name="enemies">Those that can stop it.</param>
    public IAttackable? ContinueUntilContact(float seconds, Vector2 middle, float aim, IEnumerable<IAttackable> enemies,
        ISurroundings surroundings)
    {
        if (StoppedBy is not null)
        {
            _secondsSinceContact += seconds;
            return null;
        }

        var from = BladeDirection;
        var turn = TurnTo(aim, seconds);
        var sweep = new BladeSweep(middle, from, turn, Tiles.ToPixels(numbers.ReachInTiles), surroundings);
        var enemy = sweep.FirstTouched(enemies);
        if (enemy is not null)
        {
            StopAt(enemy, middle);
        }

        return enemy;
    }

    /// <summary>
    /// Stops the blade in this Enemy at once, wherever the blade is now. On the other computers, the news of the contact
    /// can come before that of the aim.
    /// </summary>
    /// <param name="middle">Of the Raider, which the blade goes around.</param>
    public void StopAt(IAttackable enemy, Vector2 middle)
    {
        StoppedBy = enemy;
        var fromMiddle = BladeSweep.HalfWidthOf(enemy, middle) * (1 - SinksIn);
        var direction = middle.AngleToPoint(enemy.ShownPosition) + (side is SwingSide.Right ? fromMiddle : -fromMiddle);
        // The blade stays within the width of the Swing, and the whole Swing turns to the Enemy if it has to.
        var halfWidth = Mathf.Abs(StartAngle(side, numbers));
        BladeAngle = Mathf.Clamp(Mathf.AngleDifference(Aim, direction), -halfWidth, halfWidth);
        Aim = direction - BladeAngle;
    }

    // --- Helpers ---

    private static float StartAngle(SwingSide side, ISwingNumbers numbers)
    {
        var halfWidth = Mathf.DegToRad(numbers.WidthInDegrees) / 2;
        return side is SwingSide.Right ? halfWidth : -halfWidth;
    }

    /// <summary>Moves the blade on, and returns how far it turned on the screen, with the turn of the Raider.</summary>
    private float TurnTo(float aim, float seconds)
    {
        var (aimBefore, angleBefore) = (Aim, BladeAngle);
        _secondsUnderWay += seconds;
        Aim = aim;
        var start = StartAngle(side, numbers);
        BladeAngle = Mathf.Lerp(start, -start, Mathf.Min(_secondsUnderWay / numbers.SwingSeconds, 1));
        return Mathf.AngleDifference(aimBefore, aim) + BladeAngle - angleBefore;
    }
}

/// <summary>
/// The numbers of a <see cref="Swing"/> that a maker tunes.
/// </summary>
/// <remarks>
/// <see cref="Sword"/> has them as fields in the Inspector. The tests bring their own.
/// </remarks>
public interface ISwingNumbers
{
    /// <summary>How long the blade needs for its way from one side to the other.</summary>
    float SwingSeconds { get; }

    /// <summary>From one side to the other, with the aim in the middle.</summary>
    float WidthInDegrees { get; }

    /// <summary>From the middle of the Raider to the edge of an Enemy.</summary>
    float ReachInTiles { get; }

    /// <summary>How long the blade stops at an Enemy.</summary>
    float StopSeconds { get; }

    /// <summary>How long the Raider then needs to pull the blade out.</summary>
    float PullOutSeconds { get; }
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
