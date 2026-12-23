using Godot;
using Raidiance.Levels;

namespace Raidiance.Raiders;

/// <summary>
/// Keeps the last input of a player: movement, aim and trigger. The Host uses it to move the <see cref="Raider"/>.
/// </summary>
/// <remarks>
/// <para>The input comes from a different computer, and it can be incorrect or a cheat. Thus, this class does a check
/// first. It accepts input only from the player who owns the Raider, and it sets a limit to the speed.</para>
/// <para>While <see cref="RaiderHealth"/> tells that the Raider is Downed, the player can only look around.
/// The same is true while the Raider revives another, which <see cref="Reviving"/> tells.</para>
/// <para>When the connection of a player breaks, no more input comes, but the Host notices that only some seconds later.
/// Thus, after half a second without input, the Raider stands still and does not fire.</para>
/// </remarks>
public sealed class RaiderControls(long playerId, RaiderHealth health, Reviving reviving)
{
    public const float TilesPerSecond = 7.5f;

    // Input comes in every tick. This leaves room for lost messages and for a computer that is slow for a moment.
    private const float LongestSilence = 0.5f;

    private Vector2 _velocity;
    private bool _triggerHeld;
    private float _silentFor;

    public Vector2 Velocity => IsSteered ? _velocity : Vector2.Zero;

    public float Aim { get; private set; }

    public bool TriggerHeld => _triggerHeld && IsSteered;

    private bool MayAct => !health.IsDowned && !reviving.IsUnderway;

    private bool IsSteered => MayAct && _silentFor <= LongestSilence;

    /// <summary>For the Host, in each tick.</summary>
    public void Tick(float seconds) => _silentFor += seconds;

    /// <summary>The input comes from another computer, so nothing about it can be trusted.</summary>
    public void Steer(long senderId, Vector2 move, float aim, bool triggerHeld)
    {
        if (!IsOwner(senderId) || !move.IsFinite() || !float.IsFinite(aim))
        {
            return;
        }

        _velocity = move.LimitLength() * Tiles.ToPixels(TilesPerSecond);
        Aim = aim;
        _triggerHeld = triggerHeld;
        _silentFor = 0;
    }

    /// <summary>Whether pressing E, sent from another computer, may act for this Raider.</summary>
    public bool MayUse(long senderId) => IsOwner(senderId) && MayAct;

    public bool IsOwner(long senderId) => senderId == playerId;
}
