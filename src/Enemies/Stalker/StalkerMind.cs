using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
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
/// <item><see cref="StalkerWander"/>: it knows of no Raider.</item>
/// <item><see cref="StalkerCircle"/>: it noticed a Raider. It Chases the Raider and then Circles.</item>
/// <item><see cref="StalkerStrike"/>: it attacks the Raider.</item>
/// <item><see cref="StalkerSearch"/>: it lost the Raider or Sensed a noise.</item>
/// <item><see cref="StalkerRetreat"/>: Light hurt it, or it completed a Strike.</item>
/// </list>
/// <para>This class selects one of them and tells the result as a <see cref="StalkerActivity"/>. <see cref="StalkerMemory"/> tells it which Raider the Stalker is after.
/// Stalkers do not tell each other where a Raider is.</para>
/// <para>It is not a Godot node. Thus, the tests can run it without a scene. <see cref="StalkerAiController"/> makes
/// it and asks it in each tick. <see cref="StalkerHost"/> does what it decides, and <see cref="Stalker"/> is the
/// body.</para>
/// </remarks>
/// <param name="strikes">Whether it Strikes; without that one can watch it circle for as long as one likes.</param>
public sealed class StalkerMind(
    LevelOverseer levelOverseer, Paths paths, Vector2 startingSpot, Random random, StalkerStrikeTurns turns,
    IStalkerNumbers numbers, bool strikes = true)
{
    private const float TurnPerSecond = Mathf.Tau;
    // How soon it notices that something was moved or switched.
    private const float SecondsBetweenRefreshes = 0.25f;
    // Following a Raider who walks away it switches between the two all the time, which no one should hear or read.
    private const float SecondsBeforeItCounts = 0.5f;
    // PROTOTYPE: how long it still goes straight for a Raider after their Banelight.
    private const float SecondsProvoked = 1;

    private readonly StalkerMemory _memory = new(levelOverseer);
    private readonly StalkerWander _wander = new(levelOverseer, paths, startingSpot, random);
    private readonly StalkerCircle _circle = new(levelOverseer, paths, random);
    private readonly StalkerRetreat _retreat = new(levelOverseer, paths, numbers);
    private readonly StalkerStrike _strike = new(levelOverseer, paths, random, turns, numbers);
    // Only while it Searches. A new Sighting or noise makes it start over.
    private StalkerSearch? _search;
    private float _secondsUntilRefresh;
    private float _secondsOfTheOther;
    private float _staggeredFor;
    // PROTOTYPE
    private readonly GoingStraight _goingStraight = new(levelOverseer, paths);
    private float _provokedFor;

    /// <summary>PROTOTYPE. How fast it walks, as a share of its usual speed. A lunge is always as fast as ever.</summary>
    public float SpeedShare { get; set; } = 1;

    /// <summary>PROTOTYPE. Whether it starts no Strike now and breaks off its wind-up, because of a Focused beam.</summary>
    public bool IsHeld { get; set; }

    /// <summary>What it does now, or goes on with in the next tick if it has just completed something.</summary>
    public StalkerActivity Activity { get; private set; }

    /// <inheritdoc cref="StalkerMemory.Noticed"/>
    public ICharacter? Noticed => _memory.Noticed;

    /// <inheritdoc cref="StalkerMemory.Sighting"/>
    public Vector2? Sighting => _memory.Sighting;

    /// <summary>The Raider whom its Strike hit in the last tick, if any.</summary>
    public ICharacter? Struck => _strike.Struck;

    public Intent Decide(ICharacter self, IReadOnlyCollection<ICharacter> raiders, float seconds)
    {
        _strike.ForgetWhoWasStruck();
        _provokedFor -= seconds;
        if (IsHeld && Activity is not StalkerActivity.Lunging)
        {
            // It waits its usual time again once the beam is gone.
            _strike.Interrupt();
        }

        _secondsUntilRefresh -= seconds;
        // Right away when it hurts, or it could walk deeper into a Hurt Radius that was just switched on.
        if (_secondsUntilRefresh <= 0 || levelOverseer.HurtTo(self) > 0)
        {
            _secondsUntilRefresh = SecondsBetweenRefreshes;
            paths.Refresh();
        }

        _memory.Update(self, raiders, isStaggered: Activity is StalkerActivity.Staggered);
        // The first of these that has something to do goes before the others.
        return ReelIfStaggered(self, seconds)
            ?? ContinueLungeIfStarted(self, raiders, seconds)
            ?? RetreatIfNeeded(self, seconds)
            ?? ContinueWindUpIfStarted(self, seconds)
            ?? ApproachIfTimeToStrike(self, seconds)
            ?? ChaseOrCircleIfNoticed(self, seconds)
            ?? SearchIfRaiderLost(self, seconds)
            ?? Wander(self, seconds);
    }

    /// <inheritdoc cref="StalkerMemory.Sense"/>
    public void Sense(NoiseMade noise)
    {
        _memory.Sense(noise);
        // Also for another noise from the same spot, which it goes back to.
        _search = null;
    }

    /// <summary>
    /// An attack hurt it: it stops for a moment and then retreats, and the Raider who made it becomes the one it goes for.
    /// </summary>
    public void Stagger(ICharacter self, ICharacter attacker)
    {
        _staggeredFor = numbers.StaggerSeconds;
        _memory.RememberAttacker(attacker);
        _retreat.StartAwayFrom(attacker.Centre, self.Centre);
        Become(StalkerActivity.Staggered);
    }

    /// <summary>PROTOTYPE. The Banelight of these Raiders is on it, so it goes straight for one of them.</summary>
    public void Provoke(IReadOnlyCollection<ICharacter> raiders)
    {
        if (raiders.Count == 0)
        {
            return;
        }

        _provokedFor = SecondsProvoked;
        // It stays with the one it is after, or it would turn back and forth between two.
        if (!raiders.Any(_memory.IsAfter))
        {
            GoFor(raiders.First());
        }
    }

    /// <summary>PROTOTYPE. A Raider Focuses on it, which it notices from any side, unless it is after someone already.</summary>
    public void NoticeFocus(ICharacter raider)
    {
        if (Noticed is null && Sighting is null)
        {
            GoFor(raider);
        }
    }

    /// <summary>It is dead or gone, and must not hold anyone up.</summary>
    public void Leave() => _strike.Interrupt();

    // --- Helpers ---

    private void GoFor(ICharacter raider)
    {
        _memory.RememberAttacker(raider);
        _search = null;
    }

    private Intent? ReelIfStaggered(ICharacter self, float seconds)
    {
        if (Activity is not StalkerActivity.Staggered)
        {
            return null;
        }

        _staggeredFor -= seconds;
        if (_staggeredFor <= 0)
        {
            Become(StalkerActivity.Retreating);
        }

        return FacingTheSighting(self, Vector2.Zero, seconds);
    }

    // Steady Light does not stop a lunge, so it may end up in a Hurt Radius.
    private Intent? ContinueLungeIfStarted(ICharacter self, IReadOnlyCollection<ICharacter> raiders, float seconds)
    {
        if (Activity is not StalkerActivity.Lunging)
        {
            return null;
        }

        var velocity = _strike.Lunge(self, raiders.Where(raider => !raider.IsDowned), seconds);
        if (!_strike.IsLunging)
        {
            _retreat.PullBack();
            Become(StalkerActivity.Retreating);
        }

        return new Intent(velocity, self.Aim);
    }

    private Intent? RetreatIfNeeded(ICharacter self, float seconds)
    {
        if (!_retreat.IsRetreatingFromHurt && levelOverseer.HurtTo(self) > 0)
        {
            _retreat.StartFromLight();
        }

        if (_retreat.IsOver)
        {
            return null;
        }

        if (_retreat.WalkOn(self, seconds) is not { } heading)
        {
            return null;
        }

        Become(StalkerActivity.Retreating);
        return FacingTheSighting(self, heading, seconds);
    }

    // It goes on with a wind-up even if it loses track of the Raider.
    private Intent? ContinueWindUpIfStarted(ICharacter self, float seconds)
    {
        if (Activity is not StalkerActivity.WindingUp || IsHeld)
        {
            return null;
        }

        var facing = _strike.WindUp(seconds);
        if (!_strike.IsWindingUp)
        {
            Become(StalkerActivity.Lunging);
        }

        return Go(self, Vector2.Zero, tilesPerSecond: 0, facing, seconds);
    }

    private Intent? ApproachIfTimeToStrike(ICharacter self, float seconds)
    {
        if (!strikes || IsHeld || Noticed is not { } raider || _strike.ApproachOrWindUpIfPossible(self, raider) is not { } heading)
        {
            return null;
        }

        Become(_strike.IsWindingUp ? StalkerActivity.WindingUp : StalkerActivity.Approaching);
        return Go(self, heading, numbers.ChasingTilesPerSecond, facing: self.Centre.DirectionTo(raider.Centre), seconds);
    }

    private Intent? ChaseOrCircleIfNoticed(ICharacter self, float seconds)
    {
        if (Noticed is not { } raider)
        {
            return null;
        }

        if (_provokedFor > 0 && _goingStraight.WalkOn(self, raider, seconds) is { } straight)
        {
            Become(StalkerActivity.Chasing);
            _strike.Wait(raider, seconds);
            return Go(self, straight, numbers.ChasingTilesPerSecond, facing: self.Centre.DirectionTo(raider.Centre), seconds);
        }

        var heading = _circle.WalkOn(self, raider, seconds);
        TellCirclingFromChasing(seconds);
        // Also while it chases them that close, or it would never Strike one who keeps walking.
        if (Activity is StalkerActivity.Circling || _circle.IsGoingStraight || _strike.IsWithinReach(self, raider))
        {
            _strike.Wait(raider, seconds);
        }

        var speed = _circle.IsChasing ? numbers.ChasingTilesPerSecond : numbers.TilesPerSecond;
        return Go(self, heading, speed, facing: self.Centre.DirectionTo(raider.Centre), seconds);
    }

    private void TellCirclingFromChasing(float seconds)
    {
        var now = _circle.IsChasing ? StalkerActivity.Chasing : StalkerActivity.Circling;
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

    private Intent? SearchIfRaiderLost(ICharacter self, float seconds)
    {
        if (Sighting is not { } sighting)
        {
            return null;
        }

        Become(StalkerActivity.Searching);
        _search ??= new StalkerSearch(levelOverseer, paths, sighting, random, numbers);
        var heading = _search.WalkOn(self, seconds);
        if (_search.IsLookingAround)
        {
            _memory.ForgetAttacker();
        }

        if (_search.IsOver)
        {
            _memory.ForgetSighting();
        }

        return Walk(self, heading, seconds);
    }

    private Intent Wander(ICharacter self, float seconds)
    {
        Become(StalkerActivity.Wandering);
        return Walk(self, _wander.WalkOn(self, seconds), seconds);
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
            _wander.Interrupt();
        }

        if (activity is not StalkerActivity.Searching)
        {
            _search = null;
        }

        var isChasingOrCircling = activity is StalkerActivity.Chasing or StalkerActivity.Circling;
        if (!isChasingOrCircling)
        {
            _circle.Interrupt();
        }

        if (!isChasingOrCircling
            && activity is not (StalkerActivity.Approaching or StalkerActivity.WindingUp or StalkerActivity.Lunging))
        {
            _strike.Interrupt();
        }
    }

    /// <summary>Backs away from whoever it is after, so as not to lose track of them.</summary>
    private Intent FacingTheSighting(ICharacter self, Vector2 heading, float seconds) =>
        Go(self, heading, numbers.ChasingTilesPerSecond, Sighting is { } sighting ? self.Centre.DirectionTo(sighting) : heading, seconds);

    private Intent Walk(ICharacter self, Vector2 heading, float seconds) =>
        Go(self, heading, numbers.TilesPerSecond, facing: heading, seconds);

    private Intent Go(ICharacter self, Vector2 heading, float tilesPerSecond, Vector2 facing, float seconds)
    {
        var velocity = heading * Tiles.ToPixels(tilesPerSecond) * SpeedShare;
        // Its paths keep out of Hurt Radii, but one may be switched on or moved right in front of it.
        var isStopped = levelOverseer.IsStepIntoHurtRadius(self.Centre, self.Centre + velocity * seconds);
        return new Intent(
            isStopped ? Vector2.Zero : velocity,
            facing.IsZeroApprox() ? self.Aim : Mathf.RotateToward(self.Aim, facing.Angle(), TurnPerSecond * seconds));
    }
}

/// <summary>
/// The one thing that a Stalker does at a moment.
/// </summary>
/// <remarks>
/// <see cref="StalkerMind"/> selects it. <see cref="StalkerAiController"/> uses it to have the correct sound made, and
/// the debug view shows it.
/// </remarks>
public enum StalkerActivity
{
    /// <summary>It knows of no Raider.</summary>
    Wandering,

    /// <summary>It goes to where it last saw or Sensed someone, or looks around there.</summary>
    Searching,

    /// <summary>It goes after the Raider it noticed. A short dash while it circles does not count.</summary>
    Chasing,

    Circling,

    /// <summary>It left the dark to come within reach of the Raider it noticed, to Strike them.</summary>
    Approaching,

    /// <summary>It stands still, about to lunge in a direction that no longer changes.</summary>
    WindingUp,

    Lunging,

    /// <summary>An attack has stopped it in its tracks, and it cannot move yet.</summary>
    Staggered,

    /// <summary>It was hurt or has just lunged and falls back into the dark, before it goes on with what it was after.</summary>
    Retreating,
}
