using Godot;

namespace Raidiance.Weapons;

/// <summary>
/// What a Raider attacks with. Each kind decides for itself how it fires, what limits it and how it sounds;
/// the Raider only tells it, on the host, whether the trigger is held.
/// </summary>
public abstract partial class Weapon : Node2D
{
    /// <summary>For everyone, whenever it fires, so that the Raider can show it.</summary>
    [Signal]
    public delegate void FiredEventHandler();

    /// <summary>Called by the host once every physics tick.</summary>
    public abstract void Hold(bool triggerHeld, float seconds);
}
