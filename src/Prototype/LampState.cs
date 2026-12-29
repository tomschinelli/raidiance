namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. What shines at a Raider. It is one Light at a time.
/// </summary>
public enum Shining
{
    Nothing,

    /// <summary>The Lantern as a wide cone.</summary>
    Lantern,

    /// <summary>The Lantern as a shaking beam.</summary>
    Focus,

    /// <summary>The Banelamp, with the Lantern out.</summary>
    Banelamp,
}

/// <summary>
/// PROTOTYPE. What a player wants to do with their Lantern and their <see cref="Banelamp"/>. Their computer sends it to
/// the Host all the time, like the aim.
/// </summary>
/// <param name="Mode">From 0.</param>
/// <param name="Shake">How far the beam is off from where the Raider aims, in radians.</param>
/// <param name="CrosshairDistance">From the Raider, in pixels.</param>
public readonly record struct LampWish(
    bool LanternIsOn, bool WantsFocus, bool WantsBanelight, int Mode, float Shake, float CrosshairDistance)
{
    public static LampWish AtStart => new() { LanternIsOn = true };

    /// <summary>
    /// The one rule for what shines. The Host decides with it, and the player's own computer shows the same at once.
    /// </summary>
    public Shining WhatShines(bool hasFreeHands, bool hasBanelamp) => this switch
    {
        // With both buttons held, Focus wins. Without a lit Lantern, there is nothing to Focus.
        { LanternIsOn: true, WantsFocus: true } when hasFreeHands => Shining.Focus,
        { WantsBanelight: true } when hasFreeHands && hasBanelamp => Shining.Banelamp,
        { LanternIsOn: true } => Shining.Lantern,
        _ => Shining.Nothing,
    };
}

/// <summary>
/// PROTOTYPE. All that one sees of the Lantern and the <see cref="Banelamp"/> of a Raider.
/// </summary>
/// <param name="Banelamp">The one that the Raider has, also while it does not shine.</param>
/// <param name="Mode">As in <see cref="LampWish"/>, and so are the two after it.</param>
public readonly record struct LampState(
    Shining Shining, BanelampKind? Banelamp, int Mode, float Shake, float CrosshairDistance);
