using Raidiance.Raiders;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. The part of the Lantern and the <see cref="Banelamp"/> of a Raider that is only on the computer of the
/// Host. It decides what shines, and how fast the Raider walks with it.
/// </summary>
public sealed class RaiderLampsHost(Raider raider, PrototypeOptions options)
{
    private LampWish _wish = LampWish.AtStart;

    /// <summary>Of the usual speed.</summary>
    public float SpeedShare { get; private set; } = 1;

    public void KeepIfValid(LampWish wish)
    {
        if (float.IsFinite(wish.Shake) && float.IsFinite(wish.CrosshairDistance))
        {
            _wish = wish;
        }
    }

    /// <summary>For each physics tick. The Synchronizer of the Raider tells everyone.</summary>
    public void DecideWhatShines()
    {
        var banelamp = Banelamp.HeldBy(raider)?.Kind;
        raider.Shining = _wish.WhatShines(raider.CanAttack, banelamp is not null);
        raider.Mode = _wish.Mode;
        raider.Shake = _wish.Shake;
        raider.CrosshairDistance = _wish.CrosshairDistance;
        SpeedShare = PrototypeOptions.BeamOf(raider.Shining, banelamp) is { } beam ? options.Get(beam, BeamNumber.Speed) : 1;
    }
}
