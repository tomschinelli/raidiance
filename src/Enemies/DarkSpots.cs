using System;
using System.Linq;
using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>Where an Enemy with no one to go after may go next: some spot in the dark, close to another.</summary>
public sealed class DarkSpots(LevelOverseer levelOverseer, Paths paths, Random random)
{
    public const float WithinInTiles = 4;

    // How many spots to look at before giving up, when most of what is around is lit or behind walls.
    private const int SpotsToTry = 10;

    /// <summary>One in the dark with room to stand, or nothing if there hardly is any.</summary>
    /// <param name="inViewOf">Nothing may block Line of Sight from here to the spot. There is room outside of the Level too.</param>
    public Vector2? FindAround(Vector2 centre, Vector2 inViewOf) => Enumerable.Range(0, SpotsToTry)
        .Select(_ => (Vector2?)SpotAround(centre))
        .FirstOrDefault(spot => !paths.IsInOrNearLight(spot!.Value)
            && paths.HasRoom(spot.Value)
            && levelOverseer.IsClear(inViewOf, spot.Value));

    // The root spreads the spots evenly instead of crowding them in the middle.
    private Vector2 SpotAround(Vector2 centre) => centre
        + Vector2.FromAngle(random.NextSingle() * Mathf.Tau) * Tiles.ToPixels(WithinInTiles) * Mathf.Sqrt(random.NextSingle());
}
