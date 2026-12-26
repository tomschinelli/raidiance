using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// Checks the input that a player sends, and keeps the last one that is valid: movement, aim and trigger. The Host uses it
/// to move the <see cref="Raider"/>.
/// </summary>
/// <remarks>
/// <para>The input comes from a different computer, and it can be incorrect or a cheat. Thus, this class accepts input
/// only from the player who owns the Raider, and it sets a limit to the speed.</para>
/// <para>While the Raider is Downed or revives another, the player can only look around.</para>
/// </remarks>
public sealed class LastCheckedInput(long playerId, RaiderHealth health, Reviving reviving)
{
    // When a connection breaks, the Host notices only some seconds later. Until then, the Raider must not walk on.
    // Input comes in every tick, so this leaves room for lost messages and for a computer that is slow for a moment.
    private const float LongestSilence = 0.5f;

    private Vector2 _velocity;
    private bool _triggerHeld;
    private float _silentFor;

    public Vector2 Velocity => IsSteered ? _velocity : Vector2.Zero;

    public float Aim { get; private set; }

    public bool TriggerHeld => _triggerHeld && IsSteered;

    private bool MayAct => !health.IsDowned && !reviving.IsUnderway;

    private bool IsSteered => MayAct && _silentFor <= LongestSilence;

    public void Tick(float seconds) => _silentFor += seconds;

    public void KeepIfValid(long senderId, Vector2 move, float aim, bool triggerHeld)
    {
        if (!IsOwner(senderId) || !move.IsFinite() || !float.IsFinite(aim))
        {
            return;
        }

        _velocity = move.LimitLength() * Tiles.ToPixels(Raider.TilesPerSecond);
        Aim = aim;
        _triggerHeld = triggerHeld;
        _silentFor = 0;
    }

    /// <summary>Whether whoever sent it owns this Raider, and the Raider can use their hands now.</summary>
    public bool SenderMayAct(long senderId) => IsOwner(senderId) && MayAct;

    public bool IsOwner(long senderId) => senderId == playerId;
}
