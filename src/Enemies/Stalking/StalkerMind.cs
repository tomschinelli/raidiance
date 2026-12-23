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
/// <para>This class selects one of them. It uses only what this Stalker sees and Senses. Stalkers do not tell each
/// other where a Raider is, and they ignore a Raider who is Downed.</para>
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
    // Between the centres, so about two and a half Raider widths.
    private const float SensingRangeInTiles = 2.2f;
    // How soon it notices that something was moved or switched.
    private const float SecondsBetweenRefreshes = 0.25f;
    // Following a Raider who walks away it switches between the two all the time, which no one should hear or read.
    private const float SecondsBeforeItCounts = 0.5f;

    private readonly Wandering _wandering = new(levelOverseer, paths, startingSpot, random);
    private readonly Circling _circling = new(levelOverseer, paths, random);
    private readonly Retreating _retreating = new(levelOverseer, paths);
    private readonly Striking _striking = new(levelOverseer, paths, random, turns);
    private Searching? _searching;
    private float _secondsUntilRefresh;
    private float _secondsOfTheOther;
    private float _staggeredFor;
    private Vector2? _attackedFrom;
    // Whoever attacked it last, until it has noticed them or got to where they attacked from.
    private ICharacter? _unnoticedAttacker;

    /// <summary>
    /// The nearest Raider it saw or Sensed, or whoever attacked it, kept for as long as it sees or Senses them. No one
    /// while it is after an attacker it has not noticed yet.
    /// </summary>
    public ICharacter? Noticed { get; private set; }

    /// <summary>Whether it circles the Raider it noticed, rather than chasing them. A short dash does not count.</summary>
    public bool IsCircling { get; private set; }

    /// <summary>Where it last saw or Sensed someone, until it has Searched there.</summary>
    public Vector2? Sighting => _searching?.Sighting;

    /// <summary>A noise tells it only where to go, never who made it, and does not draw it away from its Raider.</summary>
    public void Sense(NoiseMade noise) => _searching = _unnoticedAttacker is null ? SearchAt(noise.At) : _searching;

    /// <summary>Whether an attack has stopped it in its tracks, and it cannot move yet.</summary>
    public bool IsStaggered => _staggeredFor > 0;

    /// <summary>Whether it stands still, about to lunge in a direction that no longer changes.</summary>
    public bool IsWindingUp => _striking.IsWindingUp;

    public bool IsLunging => _striking.IsLunging;

    /// <summary>Whether it left the dark to come within reach of the Raider it noticed, to Strike them.</summary>
    public bool IsApproaching => _striking.IsApproaching;

    /// <summary>The Raider whom its Strike hit in the last tick, if any.</summary>
    public ICharacter? Struck => _striking.Struck;

    /// <summary>Whether it was hurt or has just lunged and falls back into the dark, before it goes on with what it was after.</summary>
    public bool IsRetreating => !IsStaggered && !_retreating.IsOver;

    /// <summary>
    /// An attack hurt it: it stops for a moment and then retreats, and the Raider who made it becomes the one it goes for.
    /// If it neither sees nor Senses them, it goes to where they stood, and no one else draws it away before it is there.
    /// </summary>
    public void Stagger(ICharacter attacker)
    {
        _staggeredFor = StaggerSeconds;
        _attackedFrom = attacker.Centre;
        Noticed = null;
        _unnoticedAttacker = attacker;
        _searching = SearchAt(attacker.Centre);
    }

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

        ForgetWhoeverIsDowned(raiders);
        ICharacter[] standing = [.. raiders.Where(raider => !raider.IsDowned)];
        var wasAfterSomeone = Noticed is not null;
        Noticed = Choose(self, [.. standing.Where(raider => IsAwareOf(self, raider))]);
        _searching = Noticed is null ? _searching : SearchAt(Noticed.Centre);
        return Reel(self, seconds)
            ?? Lunge(self, standing, seconds)
            ?? Retreat(self, seconds)
            ?? WindUp(self, seconds)
            ?? GoAfterSomeone(self, wasAfterSomeone, seconds);
    }

    /// <summary>It is done with the one it is after once they are Downed, so it does not Search for them either.</summary>
    private void ForgetWhoeverIsDowned(IReadOnlyCollection<ICharacter> raiders)
    {
        if (raiders.Any(raider => raider.IsDowned && IsAfter(raider)))
        {
            Noticed = null;
            _unnoticedAttacker = null;
            _searching = null;
        }
    }

    /// <summary>Nothing unless it is staggered.</summary>
    private Intent? Reel(ICharacter self, float seconds)
    {
        if (_attackedFrom is { } attacker)
        {
            _attackedFrom = null;
            _retreating.StartAwayFrom(attacker, self.Centre);
        }

        if (!IsStaggered)
        {
            return null;
        }

        InterruptAll();
        _staggeredFor -= seconds;
        return FacingTheSighting(self, Vector2.Zero, seconds);
    }

    /// <summary>Nothing unless it lunges. Steady Light does not stop it, and it may end up in a Hurt Radius.</summary>
    private Intent? Lunge(ICharacter self, IReadOnlyCollection<ICharacter> raiders, float seconds)
    {
        if (!IsLunging)
        {
            return null;
        }

        var velocity = _striking.Lunge(self, raiders, seconds);
        if (!IsLunging)
        {
            _retreating.PullBack();
        }

        return new Intent(velocity, self.Aim);
    }

    /// <summary>Nothing unless it winds up, which it goes on with even if it loses track of the Raider.</summary>
    private Intent? WindUp(ICharacter self, float seconds) =>
        IsWindingUp ? Go(self, Vector2.Zero, tilesPerSecond: 0, _striking.WindUp(seconds), seconds) : null;

    /// <summary>Nothing unless it retreats, as steady Light makes it do too.</summary>
    private Intent? Retreat(ICharacter self, float seconds)
    {
        if (!_retreating.IsFromHurt && levelOverseer.HurtTo(self) > 0)
        {
            _retreating.StartFromLight();
        }

        if (_retreating.IsOver || _retreating.Heading(self, seconds) is not { } heading)
        {
            return null;
        }

        InterruptAll();
        return FacingTheSighting(self, heading, seconds);
    }

    /// <summary>Backs away from whoever it is after, so as not to lose track of them.</summary>
    private Intent FacingTheSighting(ICharacter self, Vector2 heading, float seconds) =>
        Go(self, heading, ChasingTilesPerSecond, Sighting is { } sighting ? self.Centre.DirectionTo(sighting) : heading, seconds);

    /// <summary>Whatever it was up to, it is about to be somewhere else, from where it has to start over.</summary>
    private void InterruptAll()
    {
        IsCircling = false;
        _circling.Interrupt();
        _striking.Interrupt();
        _wandering.Interrupt();
        _searching = Sighting is { } sighting ? SearchAt(sighting) : null;
    }

    private Intent GoAfterSomeone(ICharacter self, bool wasAfterSomeone, float seconds)
    {
        if (Noticed is not null)
        {
            _wandering.Interrupt();
            if (!wasAfterSomeone)
            {
                _striking.Interrupt();
            }

            if (Approach(self, Noticed, seconds) is { } approaching)
            {
                return approaching;
            }

            var heading = _circling.Heading(self, Noticed, seconds);
            TellCirclingFromChasing(atOnce: !wasAfterSomeone, seconds);
            // Also while it chases them that close, or it would never Strike one who keeps walking.
            if (IsCircling || _circling.IsGoingStraight || Striking.IsWithinReach(self, Noticed))
            {
                _striking.Wait(self, Noticed, seconds);
            }

            var speed = _circling.IsChasing ? ChasingTilesPerSecond : TilesPerSecond;
            return Go(self, heading, speed, facing: self.Centre.DirectionTo(Noticed.Centre), seconds);
        }

        IsCircling = false;
        if (_searching is { IsOver: false })
        {
            _wandering.Interrupt();
            return Walk(self, _searching.Heading(self, seconds), seconds);
        }

        _searching = null;
        return Walk(self, _wandering.Heading(self, seconds), seconds);
    }

    /// <summary>Nothing unless it is time to Strike and it can get to the Raider.</summary>
    private Intent? Approach(ICharacter self, ICharacter raider, float seconds)
    {
        if (!strikes || _striking.Approach(self, raider) is not { } heading)
        {
            return null;
        }

        IsCircling = false;
        _circling.Interrupt();
        return Go(self, heading, ChasingTilesPerSecond, facing: self.Centre.DirectionTo(raider.Centre), seconds);
    }

    private void TellCirclingFromChasing(bool atOnce, float seconds)
    {
        var isCirclingNow = !_circling.IsChasing;
        _secondsOfTheOther = isCirclingNow == IsCircling ? 0 : _secondsOfTheOther + seconds;
        if (atOnce || _secondsOfTheOther >= SecondsBeforeItCounts)
        {
            IsCircling = isCirclingNow;
            _secondsOfTheOther = 0;
        }
    }

    private Searching SearchAt(Vector2 sighting) => new(levelOverseer, paths, sighting, random);

    private bool IsAwareOf(ICharacter self, ICharacter raider) =>
        levelOverseer.Sees(self, raider) || levelOverseer.SensesNearby(self, raider, SensingRangeInTiles);

    /// <summary>Whether this is the one it goes for: an attacker it has not noticed yet comes before the one it noticed.</summary>
    private bool IsAfter(ICharacter raider) => raider == (_unnoticedAttacker ?? Noticed);

    // Only looks the kept one up, because whoever left the Raid is gone and cannot be asked anything.
    private ICharacter? Choose(ICharacter self, IReadOnlyCollection<ICharacter> raiders)
    {
        var kept = raiders.FirstOrDefault(IsAfter);
        // The brief Light of the attack itself may show the attacker too, but goes out before the stagger wears off.
        if (!IsStaggered && (kept is not null || _searching is not { IsLookingAround: false }))
        {
            _unnoticedAttacker = null;
        }

        return kept ?? (_unnoticedAttacker is null
            ? raiders.MinBy(raider => self.Centre.DistanceSquaredTo(raider.Centre))
            : null);
    }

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
