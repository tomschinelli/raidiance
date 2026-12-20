using Godot;
using Raidiance.Levels;

namespace Raidiance.Raiders;

/// <summary>What a Raider's own player last asked it to do, as accepted by the host.</summary>
public sealed class RaiderControls(long playerId)
{
    private const float TilesPerSecond = 7.5f;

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
