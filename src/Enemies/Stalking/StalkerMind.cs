using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// The brain of a Stalker. In each tick, it decides what the Stalker does next. Start here to understand how a Stalker
/// behaves.
/// </summary>
/// <remarks>
/// <para>Each behavior has its own class:</para>
/// <list type="bullet">
/// <item><see cref="Wandering"/>: it knows of no Raider.</item>
/// <item><see cref="Circling"/>: it noticed a Raider. It Chases the Raider and then Circles.</item>
/// <item><see cref="Striking"/>: it attacks the Raider.</item>
/// <item><see cref="Searching"/>: it lost the Raider or Sensed a noise.</item>
/// <item><see cref="Retreating"/>: Light hurt it, or it completed a Strike.</item>
/// </list>
/// <para>This class selects one of them and tells the result as a <see cref="StalkerActivity"/>. <see cref="StalkerMemory"/> tells it which Raider the Stalker is after.
/// Stalkers do not tell each other where a Raider is.</para>
/// <para>It is not a Godot node. Thus, the tests can run it without a scene. <see cref="Stalker"/> is the body.</para>
/// </remarks>
/// <param name="strikes">Whether it Strikes; without that one can watch it circle for as long as one likes.</param>
public sealed class StalkerMind(
    LevelOverseer levelOverseer, Paths paths, Vector2 startingSpot, Random random, StrikeTurns turns, bool strikes = true)
{
    public const float FieldOfViewInDegrees = 120;

    /// <summary>How long an attack that hurts it stops it in its tracks.</summary>
    public const float StaggerSeconds = 0.6f;

    private const float TilesPerSecond = RaiderControls.TilesPerSecond * 0.85f;
    private const float ChasingTilesPerSecond = RaiderControls.TilesPerSecond * 1.1f;
    private const float TurnPerSecond = Mathf.Tau;
    // How soon it notices that something was moved or switched.
    private const float SecondsBetweenRefreshes = 0.25f;
    // Following a Raider who walks away it switches between the two all the time, which no one should hear or read.
    private const float SecondsBeforeItCounts = 0.5f;

    private readonly StalkerMemory _memory = new(levelOverseer);
    private readonly Wandering _wandering = new(levelOverseer, paths, startingSpot, random);
    private readonly Circling _circling = new(levelOverseer, paths, random);
    private readonly Retreating _retreating = new(levelOverseer, paths);
    private readonly Striking _striking = new(levelOverseer, paths, random, turns);
    // Only while it Searches. A new Sighting or noise makes it start over.
    private Searching? _searching;
    private float _secondsUntilRefresh;
    private float _secondsOfTheOther;
    private float _staggeredFor;

    /// <summary>What it does now, or goes on with in the next tick if it has just completed something.</summary>
    public StalkerActivity Activity { get; private set; }

    /// <inheritdoc cref="StalkerMemory.Noticed"/>
    public ICharacter? Noticed => _memory.Noticed;

    /// <inheritdoc cref="StalkerMemory.Sighting"/>
    public Vector2? Sighting => _memory.Sighting;

    /// <inheritdoc cref="StalkerMemory.Sense"/>
    public void Sense(NoiseMade noise)
    {
        _memory.Sense(noise);
        // Also for another noise from the same spot, which it goes back to.
        _searching = null;
    }

    /// <summary>The Raider whom its Strike hit in the last tick, if any.</summary>
    public ICharacter? Struck => _striking.Struck;

    /// <summary>
    /// An attack hurt it: it stops for a moment and then retreats, and the Raider who made it becomes the one it goes for.
    /// </summary>
    public void Stagger(ICharacter self, ICharacter attacker)
    {
        _staggeredFor = StaggerSeconds;
        _memory.RememberAttacker(attacker);
        _retreating.StartAwayFrom(attacker.Centre, self.Centre);
        Become(StalkerActivity.Staggered);
    }

    // PROTOTYPE. What it does after the Stagger: 0 Retreats, 1 stays in the fight, 2 Strikes back at once.
    public void PrototypeStagger(ICharacter self, ICharacter attacker, float forSeconds, int after)
    {
        Stagger(self, attacker);
        _staggeredFor = forSeconds;
        _strikesBack = after == 2;
        if (after != 0)
        {
            _retreating.Cancel();
        }
    }

    // PROTOTYPE. It stops for an instant, which breaks off a Strike, but nothing else that it does.
    public void PrototypeFlinch(ICharacter attacker, float forSeconds)
    {
        PrototypeNotice(attacker);
        if (Activity is StalkerActivity.WindingUp or StalkerActivity.Lunging)
        {
            _striking.Interrupt();
            Become(StalkerActivity.Circling);
        }

        _flinchesFor = forSeconds;
    }

    // PROTOTYPE
    public void PrototypeStrikeSoon() => _striking.StrikeSoon();

    // PROTOTYPE. A hit that does not stop it still tells it who made it.
    public void PrototypeNotice(ICharacter attacker)
    {
        if (Noticed != attacker)
        {
            _memory.RememberAttacker(attacker);
        }
    }

    // PROTOTYPE
    public bool PrototypeIsStopped => Activity is StalkerActivity.Staggered || _flinchesFor > 0;

    private bool _strikesBack;
    private float _flinchesFor;

    /// <summary>It is dead or gone, and must not hold anyone up.</summary>
    public void Leave() => _striking.Interrupt();

    public Intent Decide(ICharacter self, IReadOnlyCollection<ICharacter> raiders, float seconds)
    {
        _striking.StartTick();
        _secondsUntilRefresh -= seconds;
        // Right away when it hurts, or it could walk deeper into a Hurt Radius that was just switched on.
        if (_secondsUntilRefresh <= 0 || levelOverseer.HurtTo(self) > 0)
        {
            _secondsUntilRefresh = SecondsBetweenRefreshes;
            paths.Refresh();
        }

        _memory.Update(self, raiders, isStaggered: Activity is StalkerActivity.Staggered);
        if (_flinchesFor > 0 && Activity is not StalkerActivity.Staggered)
        {
            _flinchesFor -= seconds;
            return FacingTheSighting(self, Vector2.Zero, seconds);
        }

        // The first of these that has something to do goes before the others.
        return Reel(self, seconds)
            ?? Lunge(self, raiders, seconds)
            ?? Retreat(self, seconds)
            ?? WindUp(self, seconds)
            ?? Approach(self, seconds)
            ?? ChaseOrCircle(self, seconds)
            ?? Search(self, seconds)
            ?? Wander(self, seconds);
    }

    /// <summary>
    /// The only place where what it did before is broken off, so that it starts over the next time. The wait before a
    /// Strike goes on for as long as it is after a Raider.
    /// </summary>
    private void Become(StalkerActivity activity)
    {
        if (activity == Activity)
        {
            return;
        }

        Activity = activity;
        if (activity is not StalkerActivity.Wandering)
        {
            _wandering.Interrupt();
        }

        if (activity is not StalkerActivity.Searching)
        {
            _searching = null;
        }

        var isChasingOrCircling = activity is StalkerActivity.Chasing or StalkerActivity.Circling;
        if (!isChasingOrCircling)
        {
            _circling.Interrupt();
        }

        if (!isChasingOrCircling
            && activity is not (StalkerActivity.Approaching or StalkerActivity.WindingUp or StalkerActivity.Lunging))
        {
            _striking.Interrupt();
        }
    }

    /// <summary>Nothing unless it is staggered.</summary>
    private Intent? Reel(ICharacter self, float seconds)
    {
        if (Activity is not StalkerActivity.Staggered)
        {
            return null;
        }

        _staggeredFor -= seconds;
        if (_staggeredFor <= 0)
        {
            Become(StalkerActivity.Retreating);
            if (_strikesBack)
            {
                _strikesBack = false;
                _striking.StrikeSoon();
            }
        }

        return FacingTheSighting(self, Vector2.Zero, seconds);
    }

    /// <summary>Nothing unless it lunges. Steady Light does not stop it, and it may end up in a Hurt Radius.</summary>
    private Intent? Lunge(ICharacter self, IReadOnlyCollection<ICharacter> raiders, float seconds)
    {
        if (Activity is not StalkerActivity.Lunging)
        {
            return null;
        }

        var velocity = _striking.Lunge(self, raiders.Where(raider => !raider.IsDowned), seconds);
        if (!_striking.IsLunging)
        {
            _retreating.PullBack();
            Become(StalkerActivity.Retreating);
        }

        return new Intent(velocity, self.Aim);
    }

    /// <summary>Nothing unless it retreats, as steady Light makes it do too.</summary>
    private Intent? Retreat(ICharacter self, float seconds)
    {
        if (!_retreating.IsFromHurt && levelOverseer.HurtTo(self) > 0)
        {
            // PROTOTYPE: normal Light no longer hurts, so it only gets out of the bright core.
            _retreating.PullBack();
        }

        if (_retreating.IsOver || _retreating.Heading(self, seconds) is not { } heading)
        {
            return null;
        }

        Become(StalkerActivity.Retreating);
        return FacingTheSighting(self, heading, seconds);
    }

    /// <summary>Nothing unless it winds up, which it goes on with even if it loses track of the Raider.</summary>
    private Intent? WindUp(ICharacter self, float seconds)
    {
        if (Activity is not StalkerActivity.WindingUp)
        {
            return null;
        }

        var facing = _striking.WindUp(seconds);
        if (!_striking.IsWindingUp)
        {
            Become(StalkerActivity.Lunging);
        }

        return Go(self, Vector2.Zero, tilesPerSecond: 0, facing, seconds);
    }

    /// <summary>Nothing unless it is time to Strike the Raider it noticed and it can get to them.</summary>
    private Intent? Approach(ICharacter self, float seconds)
    {
        if (!strikes || Noticed is not { } raider || _striking.Approach(self, raider) is not { } heading)
        {
            return null;
        }

        Become(_striking.IsWindingUp ? StalkerActivity.WindingUp : StalkerActivity.Approaching);
        return Go(self, heading, ChasingTilesPerSecond, facing: self.Centre.DirectionTo(raider.Centre), seconds);
    }

    /// <summary>Nothing unless it noticed a Raider.</summary>
    private Intent? ChaseOrCircle(ICharacter self, float seconds)
    {
        if (Noticed is not { } raider)
        {
            return null;
        }

        var heading = _circling.Heading(self, raider, seconds);
        TellCirclingFromChasing(seconds);
        // Also while it chases them that close, or it would never Strike one who keeps walking.
        if (Activity is StalkerActivity.Circling || _circling.IsGoingStraight || Striking.IsWithinReach(self, raider))
        {
            _striking.Wait(self, raider, seconds);
        }

        var speed = _circling.IsChasing ? ChasingTilesPerSecond : TilesPerSecond;
        return Go(self, heading, speed, facing: self.Centre.DirectionTo(raider.Centre), seconds);
    }

    private void TellCirclingFromChasing(float seconds)
    {
        var now = _circling.IsChasing ? StalkerActivity.Chasing : StalkerActivity.Circling;
        var shown = Activity is StalkerActivity.Circling ? StalkerActivity.Circling : StalkerActivity.Chasing;
        var hasJustNoticedThem = Activity is StalkerActivity.Wandering or StalkerActivity.Searching;
        _secondsOfTheOther = now == shown ? 0 : _secondsOfTheOther + seconds;
        if (hasJustNoticedThem || _secondsOfTheOther >= SecondsBeforeItCounts)
        {
            shown = now;
            _secondsOfTheOther = 0;
        }

        Become(shown);
    }

    /// <summary>Nothing unless it has a Sighting.</summary>
    private Intent? Search(ICharacter self, float seconds)
    {
        if (Sighting is not { } sighting)
        {
            return null;
        }

        Become(StalkerActivity.Searching);
        _searching ??= new Searching(levelOverseer, paths, sighting, random);
        var heading = _searching.Heading(self, seconds);
        if (_searching.IsLookingAround)
        {
            _memory.ForgetAttacker();
        }

        if (_searching.IsOver)
        {
            _memory.ForgetSighting();
        }

        return Walk(self, heading, seconds);
    }

    private Intent Wander(ICharacter self, float seconds)
    {
        Become(StalkerActivity.Wandering);
        return Walk(self, _wandering.Heading(self, seconds), seconds);
    }

    /// <summary>Backs away from whoever it is after, so as not to lose track of them.</summary>
    private Intent FacingTheSighting(ICharacter self, Vector2 heading, float seconds) =>
        Go(self, heading, ChasingTilesPerSecond, Sighting is { } sighting ? self.Centre.DirectionTo(sighting) : heading, seconds);

    private Intent Walk(ICharacter self, Vector2 heading, float seconds) =>
        Go(self, heading, TilesPerSecond, facing: heading, seconds);

    private Intent Go(ICharacter self, Vector2 heading, float tilesPerSecond, Vector2 facing, float seconds)
    {
        var velocity = heading * Tiles.ToPixels(tilesPerSecond);
        // Its paths keep out of Hurt Radii, but one may be switched on or moved right in front of it.
        var isStopped = levelOverseer.IsStepIntoHurtRadius(self.Centre, self.Centre + velocity * seconds);
        return new Intent(
            isStopped ? Vector2.Zero : velocity,
            facing.IsZeroApprox() ? self.Aim : Mathf.RotateToward(self.Aim, facing.Angle(), TurnPerSecond * seconds));
    }
}
