using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// The part of the <see cref="Hands"/> of a Raider that is only on the computer of the Host. It decides if the use key can
/// do what the player wants, and then does it. It also makes the Raider let go of what they hold.
/// </summary>
/// <remarks>
/// It does not change the <see cref="Hands"/> itself. The object goes into the hands or out of them on every computer.
/// </remarks>
public sealed class HandsHost(Hands hands)
{
    /// <summary>
    /// Whether the use key may do this to the thing its player chose. By now it may do something else, such as after a second
    /// press before the host answered the first, and then the press must not undo the first one.
    /// </summary>
    public bool MayUse(Vector2 raider, IUsable thing, Usage usage)
    {
        var isWithinReach = hands.Held is { } held ? ReferenceEquals(thing, held) : UseRange.MayStillUse(raider, thing);
        return isWithinReach && usage == hands.WhatUseKeyDoesTo(thing);
    }

    /// <summary>Only once <see cref="MayUse"/> allows it. With full hands, all that the use key does is to let go.</summary>
    public void UseOrLetGo(Raider raider, IUsable thing)
    {
        if (hands.AreFull)
        {
            LetGoIfHolding();
        }
        else
        {
            thing.BeUsedByOnHost(raider);
        }
    }

    /// <summary>The only way to make a Raider let go, for each possible reason.</summary>
    public void LetGoIfHolding() => hands.Held?.BeLetGoOnHost();
}
