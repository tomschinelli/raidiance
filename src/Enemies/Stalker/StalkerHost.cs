using System;
using System.Collections.Generic;
using Godot;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// The part of a <see cref="Stalker"/> that is only on the computer of the Host. It decides what the Stalker does,
/// Senses noises, counts its Health and hits Raiders.
/// </summary>
/// <remarks>
/// <para><see cref="StalkerMind"/> has the rules of its behavior. This class gives them what happens in the Level, and
/// has the Stalker tell the result to all players.</para>
/// <para>See <see cref="EnemyHost"/> for the movement that all Enemies have.</para>
/// </remarks>
public sealed class StalkerHost(Stalker stalker) : EnemyHost(stalker)
{
    private readonly Stalker _stalker = stalker;
    private readonly Vector2 _startingSpot = stalker.Centre;
    private readonly EnemyHealth _health = new(stalker.HealthLeft);
    private StalkerMind? _mind;
    // Kept as text, because a Raider who leaves may be gone before the next decision.
    private string _state = "";
    // Remembered, because Godot makes a new object with a finalizer each time it is asked for a name.
    private (ICharacter? Raider, string Name) _noticed = (null, "");

    public override string State => _health.IsDead ? "dead" : _state;

    public override Vector2? Sighting => _mind?.Sighting;

    // Made when first needed, because the Level is ready before the Game has its rules.
    private StalkerMind Mind => _mind ??= new StalkerMind(
        Rules.LevelOverseer, Rules.Paths, _startingSpot, Random.Shared, Rules.StalkerStrikeTurns, numbers: _stalker);

    protected override Intent Decide(IReadOnlyCollection<Raider> raiders, float seconds)
    {
        var before = Mind.Activity;
        var intent = Mind.Decide(_stalker, raiders, seconds);
        _stalker.IsCircling = Mind.Activity is StalkerActivity.Circling;
        GrowlOrStopIfChanged(before, Mind.Activity);
        if (Mind.Struck is Raider struck)
        {
            struck.TakeStrikeOnHost(from: _stalker.Centre);
        }

        _state = Describe(Mind);
        return intent;
    }

    public override void Sense(NoiseMade noise) => _mind?.Sense(noise);

    /// <summary>
    /// Every attack by a Raider staggers it, and that Raider becomes the one it goes for. Steady Light takes health and
    /// drives it back, but neither staggers it nor shows as a hit.
    /// </summary>
    public void HurtIfPossible(float amount, ICharacter? attacker)
    {
        // Nobody can be hurt once the Raid has a result.
        if (Game.IsDecided || !_health.Hurt(amount))
        {
            return;
        }

        _stalker.HealthLeft = _health.Current;
        if (attacker is not null)
        {
            Mind.Stagger(_stalker, attacker);
        }

        if (_health.IsDead)
        {
            Mind.Leave();
            _stalker.HostTellsToDie();
        }
        else if (attacker is not null)
        {
            _stalker.HostTellsToShowHit();
        }
    }

    // --- Helpers ---

    private void GrowlOrStopIfChanged(StalkerActivity before, StalkerActivity now)
    {
        if (now is StalkerActivity.WindingUp && before is not StalkerActivity.WindingUp)
        {
            _stalker.HostTellsToGrowl();
        }
        else if (before is StalkerActivity.WindingUp && now is not (StalkerActivity.WindingUp or StalkerActivity.Lunging))
        {
            _stalker.HostTellsToStopGrowling();
        }
    }

    // The checks that run the game read these words.
    private string Describe(StalkerMind mind) => mind.Activity switch
    {
        StalkerActivity.Staggered => "staggered",
        StalkerActivity.Retreating => "retreating",
        StalkerActivity.WindingUp => "winding up",
        StalkerActivity.Lunging => "lunging",
        StalkerActivity.Approaching => $"approaching {NameOf(mind.Noticed!)}",
        StalkerActivity.Circling => $"circling {NameOf(mind.Noticed!)}",
        StalkerActivity.Chasing => $"chasing {NameOf(mind.Noticed!)}",
        StalkerActivity.Searching => "Searching",
        _ => "wandering",
    };

    private string NameOf(ICharacter raider)
    {
        if (raider != _noticed.Raider)
        {
            _noticed = (raider, ((Node)raider).Name.ToString());
        }

        return _noticed.Name;
    }
}
