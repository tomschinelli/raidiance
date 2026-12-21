using Godot;
using Raidiance.Levels;

namespace Raidiance.Raiders;

/// <summary>
/// Keeps the last input of a player: movement, aim and trigger. The Host uses it to move the <see cref="Raider"/>.
/// </summary>
/// <remarks>
/// The input comes from a different computer, and it can be incorrect or a cheat. Thus, this class does a check first.
/// It accepts input only from the player who owns the Raider, and it sets a limit to the speed.
/// </remarks>
public sealed class RaiderControls(long playerId)
{
    public const float TilesPerSecond = 7.5f;

    public Vector2 Velocity { get; private set; }

    public float Aim { get; private set; }

    public bool TriggerHeld { get; private set; }

    /// <summary>The input comes from another computer, so nothing about it can be trusted.</summary>
    public void Steer(long senderId, Vector2 move, float aim, bool triggerHeld)
    {
        if (senderId != playerId || !move.IsFinite() || !float.IsFinite(aim))
        {
            return;
        }

        Velocity = move.LimitLength() * Tiles.ToPixels(TilesPerSecond);
        Aim = aim;
        TriggerHeld = triggerHeld;
    }

    /// <summary>Whether pressing E, sent from another computer, may act for this Raider.</summary>
    public bool MayUse(long senderId) => senderId == playerId;
}
