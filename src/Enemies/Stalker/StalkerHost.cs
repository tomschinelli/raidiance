using Godot;
using Raidiance.Prototype;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// The part of a <see cref="Stalker"/> that is only on the computer of the Host. It does what the Stalker wants, lets its
/// Strikes hit Raiders, and counts its Health until it dies.
/// </summary>
/// <remarks>
/// <para><see cref="StalkerAiController"/> decides what the Stalker wants.</para>
/// <para>See <see cref="EnemyHost"/> for the movement that all Enemies have.</para>
/// </remarks>
public sealed class StalkerHost(Stalker stalker, StalkerAiController controller, WardHost ward) : EnemyHost(stalker)
{
    private readonly Stalker _stalker = stalker;
    private readonly EnemyHealth _health = new(stalker.HealthLeft);

    public override string State => _health.IsDead ? "dead" : controller.State;

    public override Vector2? Sighting => controller.Sighting;

    public override void MoveAndAct(float seconds)
    {
        // PROTOTYPE
        if (!Game.IsDecided)
        {
            ward.Continue(seconds);
        }

        if (_stalker.Ward.IsWholeGridFilled)
        {
            Die();
            return;
        }

        if (_stalker.Place.IsDummy)
        {
            return;
        }

        var intent = controller.Decide(seconds);
        controller.Struck?.TakeStrikeOnHost(from: _stalker.Centre);
        Move(intent, seconds);
    }

    public override void Sense(NoiseMade noise) => controller.Sense(noise);

    /// <summary>PROTOTYPE. It is gone, and must not hold anyone up.</summary>
    public void Leave() => controller.Leave();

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
            controller.Stagger(attacker);
        }

        if (_health.IsDead)
        {
            controller.Leave();
            _stalker.HostTellsToDie();
        }
        else if (attacker is not null)
        {
            _stalker.HostTellsToShowHit();
        }
    }

    // --- Helpers ---

    /// <summary>PROTOTYPE.</summary>
    private void Die()
    {
        _health.Hurt(_health.Current);
        _stalker.HealthLeft = 0;
        controller.Leave();
        _stalker.HostTellsToDie();
        if (_stalker.Place.IsDummy)
        {
            Game.EnemyRounds.BringBackLaterOnHost(_stalker);
        }
    }
}
