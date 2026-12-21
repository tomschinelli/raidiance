using Godot;

namespace Raidiance.Weapons;

/// <summary>
/// The base class of all Weapons. A Raider uses a Weapon to attack with Light.
/// </summary>
/// <remarks>
/// The <see cref="Raiders.Raider"/> only tells the Weapon if the player holds the trigger. Each type of Weapon, such as
/// <see cref="Gun"/>, decides how it fires, what limits it and how it sounds.
/// </remarks>
public abstract partial class Weapon : Node2D
{
    /// <summary>For everyone, whenever it fires, so that the Raider can show it.</summary>
    [Signal]
    public delegate void FiredEventHandler();

    /// <summary>Called by the host once every physics tick.</summary>
    public abstract void Hold(bool triggerHeld, float seconds);
}
