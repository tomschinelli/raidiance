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
/// It relies only on what it sees itself, never on what other Enemies know.
/// </summary>
public sealed class StalkerMind(LevelOverseer levelOverseer, Vector2 startingSpot, Random random)
{
    public const float FieldOfViewInDegrees = 120;

    private const float TilesPerSecond = RaiderControls.TilesPerSecond * 0.85f;
    private const float TurnPerSecond = Mathf.Tau;
    // Between the centres, so about four Raider widths.
    private const float KeptDistanceInTiles = 3.5f;

    private readonly Wandering _wandering = new(levelOverseer, startingSpot, random);

    /// <summary>The nearest Raider it sees, for as long as it sees them.</summary>
    public ICharacter? Noticed { get; private set; }

    public Intent Decide(ICharacter self, IEnumerable<ICharacter> raiders, float seconds)
    {
        Noticed = raiders.Where(raider => levelOverseer.Sees(self, raider))
            .MinBy(raider => self.Centre.DistanceSquaredTo(raider.Centre));
        if (Noticed is null)
        {
            var heading = _wandering.Heading(self, seconds);
            return Go(self, heading, facing: heading, seconds);
        }

        _wandering.Interrupt();

        var isFar = self.Centre.DistanceTo(Noticed.Centre) > Tiles.ToPixels(KeptDistanceInTiles);
        var towards = self.Centre.DirectionTo(Noticed.Centre);
        return Go(self, isFar ? towards : Vector2.Zero, facing: towards, seconds);
    }

    private static Intent Go(ICharacter self, Vector2 heading, Vector2 facing, float seconds) => new(
        heading * Tiles.ToPixels(TilesPerSecond),
        facing.IsZeroApprox() ? self.Aim : Mathf.RotateToward(self.Aim, facing.Angle(), TurnPerSecond * seconds));
}
