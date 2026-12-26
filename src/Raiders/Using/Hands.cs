using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// The hands of a Raider. They are free, or they are full because the Raider holds one <see cref="IHoldable"/>. With
/// full hands, the E key only lets go of that object.
/// </summary>
/// <remarks>
/// Each computer has the hands of all Raiders, because all players see what a <see cref="Raider"/> holds. Only the Host
/// decides when they change. <see cref="LetGo"/> is the only way to make a Raider let go, for each possible reason.
/// </remarks>
public sealed class Hands
{
    private const float PromptSeconds = 4;

    private float _secondsLeftToPrompt;

    /// <summary>Whenever they get full or empty.</summary>
    public event Action? Changed;

    public IHoldable? Held { get; private set; }

    public bool AreFull => Held is not null;

    /// <summary>For what is held to call on every computer, once the host has decided it.</summary>
    public void Take(IHoldable thing)
    {
        Held = thing;
        _secondsLeftToPrompt = PromptSeconds;
        Changed?.Invoke();
    }

    /// <summary>For what was held to call on every computer. To make a Raider let go, use <see cref="LetGo"/>.</summary>
    public void Empty()
    {
        Held = null;
        Changed?.Invoke();
    }

    /// <summary>For the host only. With free hands, it does nothing.</summary>
    public void LetGo() => Held?.LetGo();

    public void Tick(float seconds) => _secondsLeftToPrompt = Mathf.Max(_secondsLeftToPrompt - seconds, 0);

    /// <summary>The one thing E acts on.</summary>
    public IUsable? Choose(Vector2 raider, IEnumerable<IUsable> things) => Held ?? UseRange.Choose(raider, things);

    /// <summary>What E does to the chosen thing, whether a prompt says so or not.</summary>
    public Usage? WhatEDoesTo(IUsable? chosen) => Held is null ? chosen?.Offers : Held.OffersItsHolder;

    /// <summary>What the prompt says about the chosen thing. For something held, it goes away after a while.</summary>
    public Usage? Prompt(IUsable? chosen) => AreFull && _secondsLeftToPrompt <= 0 ? null : WhatEDoesTo(chosen);

    /// <summary>
    /// Whether the host lets E do this to the thing its player chose. By now it may do something else, such as after a
    /// second press before the host answered the first, and then the press must not undo the first one.
    /// </summary>
    public bool MayUse(Vector2 raider, IUsable thing, Usage usage) =>
        (Held is null ? UseRange.MayStillUse(raider, thing) : ReferenceEquals(thing, Held)) && usage == WhatEDoesTo(thing);

    /// <summary>For the host only, once <see cref="MayUse"/> allows it.</summary>
    public void Use(Raider raider, IUsable thing)
    {
        if (AreFull)
        {
            LetGo();
        }
        else
        {
            thing.Use(raider);
        }
    }
}

/// <summary>
/// Selects the one Usable that the E key uses. The Usable must be near the Raider.
/// </summary>
/// <remarks>
/// The computer of the player selects the Usable. The Host then does a second check. It permits a larger distance,
/// because the Raider can move before the message arrives. <see cref="Hands"/> asks this class only while the Raider
/// holds nothing.
/// </remarks>
public static class UseRange
{
    private const float InTiles = 1.5f;

    // Beyond the range, for how far a Raider walks between its player pressing E and the host hearing of it.
    private const float LeewayForTheHostInTiles = 1;

    /// <summary>The one thing E acts on, and so the only one with a prompt.</summary>
    public static IUsable? Choose(Vector2 raider, IEnumerable<IUsable> things) => things
        .Where(thing => thing.Offers is not null && raider.DistanceTo(thing.Centre) <= Tiles.ToPixels(InTiles))
        .OrderBy(thing => thing.Offers)
        .ThenBy(thing => raider.DistanceTo(thing.Centre))
        .FirstOrDefault();

    /// <summary>
    /// Whether the host lets E act on the thing its player was prompted with. The host has the Raider a
    /// little further along than the player did, so it allows some leeway beyond the range.
    /// </summary>
    public static bool MayStillUse(Vector2 raider, IUsable thing) =>
        thing.Offers is not null && raider.DistanceTo(thing.Centre) <= Tiles.ToPixels(InTiles + LeewayForTheHostInTiles);
}
