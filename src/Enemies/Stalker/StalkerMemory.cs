using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// What a Stalker knows of the Raiders: whom it is after, and the Sighting where it last saw or Sensed someone.
/// </summary>
/// <remarks>
/// <para>The Stalker goes after one Raider at a time. An attacker comes first, also if the Stalker did not notice them
/// yet. The Stalker ignores a Raider who is Downed. It knows only what it sees and Senses itself.</para>
/// <para><see cref="StalkerMind"/> uses this class to decide what the Stalker does. <see cref="LevelOverseer"/> tells
/// this class whom the Stalker sees and Senses.</para>
/// </remarks>
public sealed class StalkerMemory(LevelOverseer levelOverseer)
{
    // Between the centres, so about two and a half Raider widths.
    private const float SensingRangeInTiles = 2.2f;

    // Whoever attacked it last, until it has noticed them or got to where they attacked from.
    private ICharacter? _unnoticedAttacker;

    /// <summary>
    /// The nearest Raider it saw or Sensed, or whoever attacked it, kept for as long as it sees or Senses them. No one
    /// while it is after an attacker it has not noticed yet.
    /// </summary>
    public ICharacter? Noticed { get; private set; }

    /// <summary>Where it last saw or Sensed someone, until it has Searched there.</summary>
    public Vector2? Sighting { get; private set; }

    /// <summary>To be called every tick, with all Raiders in the Raid.</summary>
    /// <param name="isStaggered">Whether an attack has just hurt it, whose brief Light may show the attacker.</param>
    public void Update(ICharacter self, IReadOnlyCollection<ICharacter> raiders, bool isStaggered)
    {
        ForgetWhoeverIsDowned(raiders);
        Noticed = Choose(self, [.. raiders.Where(raider => !raider.IsDowned && IsAwareOf(self, raider))], isStaggered);
        Sighting = Noticed?.Centre ?? Sighting;
    }

    /// <summary>A noise tells it only where to go, never who made it, and does not draw it away from its Raider.</summary>
    public void Sense(NoiseMade noise) => Sighting = _unnoticedAttacker is null ? noise.At : Sighting;

    /// <summary>
    /// The attacker becomes the one it goes for. If it neither sees nor Senses them, it goes to where they stood, and no
    /// one else draws it away before it is there.
    /// </summary>
    public void RememberAttacker(ICharacter attacker)
    {
        Noticed = null;
        _unnoticedAttacker = attacker;
        Sighting = attacker.Centre;
    }

    /// <summary>To be called when it is at the Sighting: an attacker it did not find there is no longer the one it is after.</summary>
    public void ForgetAttacker() => _unnoticedAttacker = null;

    /// <summary>To be called when it has Searched for long enough.</summary>
    public void ForgetSighting() => Sighting = null;

    // --- Helpers ---

    /// <summary>It is done with the one it is after once they are Downed, so it does not Search for them either.</summary>
    private void ForgetWhoeverIsDowned(IReadOnlyCollection<ICharacter> raiders)
    {
        if (raiders.Any(raider => raider.IsDowned && IsAfter(raider)))
        {
            Noticed = null;
            ForgetAttacker();
            ForgetSighting();
        }
    }

    // Only looks the kept one up, because whoever left the Raid is gone and cannot be asked anything.
    private ICharacter? Choose(ICharacter self, IReadOnlyCollection<ICharacter> raiders, bool isStaggered)
    {
        var kept = raiders.FirstOrDefault(IsAfter);
        // The Light of the attack goes out before the stagger wears off, and until then they may be back in Darkness.
        if (kept is not null && !isStaggered)
        {
            ForgetAttacker();
        }

        return kept ?? (_unnoticedAttacker is null
            ? raiders.MinBy(raider => self.Centre.DistanceSquaredTo(raider.Centre))
            : null);
    }

    /// <summary>Whether this is the one it goes for: an attacker it has not noticed yet comes before the one it noticed.</summary>
    private bool IsAfter(ICharacter raider) => raider == (_unnoticedAttacker ?? Noticed);

    private bool IsAwareOf(ICharacter self, ICharacter raider) =>
        levelOverseer.Sees(self, raider) || levelOverseer.SensesNearby(self, raider, SensingRangeInTiles);
}
