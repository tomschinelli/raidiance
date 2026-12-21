using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Levels;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Decides what a Stalker does: it wanders until it notices a Raider, then turns to them and comes close.
/// Where it Sensed a noise or lost track of its Raider, it goes to look.
/// It relies only on what it sees and Senses itself, never on what other Enemies know.
/// </summary>
public sealed class StalkerMind(LevelOverseer levelOverseer, Vector2 startingSpot, Random random)
{
    public const float FieldOfViewInDegrees = 120;

    private const float TilesPerSecond = RaiderControls.TilesPerSecond * 0.85f;
    private const float TurnPerSecond = Mathf.Tau;
    // Between the centres, so about two and a half Raider widths.
    private const float SensingRangeInTiles = 2.2f;
    // Between the centres, so about four Raider widths.
    private const float KeptDistanceInTiles = 3.5f;

    private readonly Wandering _wandering = new(levelOverseer, startingSpot, random);
    private Errand? _toSighting;

    /// <summary>The nearest Raider it saw or Sensed, kept for as long as it sees or Senses them.</summary>
    public ICharacter? Noticed { get; private set; }

    /// <summary>Where it last saw or Sensed someone, until it has been there.</summary>
    public Vector2? Sighting => _toSighting?.Goal;

    /// <summary>A noise tells it only where to go, never who made it, and does not draw it away from its Raider.</summary>
    public void Sense(NoiseMade noise) => _toSighting = new Errand(noise.At);

    public Intent Decide(ICharacter self, IEnumerable<ICharacter> raiders, float seconds)
    {
        Noticed = Choose(self, [.. raiders.Where(raider => IsAwareOf(self, raider))]);
        if (Noticed is not null)
        {
            _wandering.Interrupt();
            _toSighting = new Errand(Noticed.Centre);
            return ComeCloseTo(self, Noticed.Centre, seconds);
        }

        if (_toSighting is not null && !_toSighting.IsOver(self, seconds))
        {
            _wandering.Interrupt();
            return Walk(self, self.Centre.DirectionTo(_toSighting.Goal), seconds);
        }

        _toSighting = null;
        return Walk(self, _wandering.Heading(self, seconds), seconds);
    }

    private static Intent ComeCloseTo(ICharacter self, Vector2 raider, float seconds)
    {
        var isFar = self.Centre.DistanceTo(raider) > Tiles.ToPixels(KeptDistanceInTiles);
        var towards = self.Centre.DirectionTo(raider);
        return Go(self, isFar ? towards : Vector2.Zero, facing: towards, seconds);
    }

    private bool IsAwareOf(ICharacter self, ICharacter raider) =>
        levelOverseer.Sees(self, raider) || levelOverseer.SensesNearby(self, raider, SensingRangeInTiles);

    // Only looks the kept one up, because whoever left the Raid is gone and cannot be asked anything.
    private ICharacter? Choose(ICharacter self, IReadOnlyCollection<ICharacter> raiders) =>
        raiders.FirstOrDefault(raider => raider == Noticed)
        ?? raiders.MinBy(raider => self.Centre.DistanceSquaredTo(raider.Centre));

    private static Intent Walk(ICharacter self, Vector2 heading, float seconds) =>
        Go(self, heading, facing: heading, seconds);

    private static Intent Go(ICharacter self, Vector2 heading, Vector2 facing, float seconds) => new(
        heading * Tiles.ToPixels(TilesPerSecond),
        facing.IsZeroApprox() ? self.Aim : Mathf.RotateToward(self.Aim, facing.Angle(), TurnPerSecond * seconds));
}
