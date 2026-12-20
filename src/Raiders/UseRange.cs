using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Levels;

namespace Raidiance.Raiders;

/// <summary>How close a Raider must be to use a thing with E, and which one thing E acts on.</summary>
public static class UseRange
{
    private const float InTiles = 1.5f;

    // Beyond the range, for how far a Raider walks between its player pressing E and the host hearing of it.
    private const float LeewayForTheHostInTiles = 1;

    /// <summary>The one thing E acts on, and so the only one with a prompt.</summary>
    public static IUsable? Choose(Vector2 raider, IEnumerable<IUsable> things) => things
        .Where(thing => thing.Offers is not null && raider.DistanceTo(thing.Centre) <= Tiles.ToPixels(InTiles))
        .OrderBy(thing => thing.Offers)
        .ThenBy(thing => raider.DistanceTo(thing.Centre))
        .FirstOrDefault();

    /// <summary>
    /// Whether the host lets E act on the thing its player was prompted with. The host has the Raider a
    /// little further along than the player did, so it allows some leeway beyond the range.
    /// </summary>
    public static bool MayStillUse(Vector2 raider, IUsable thing) =>
        thing.Offers is not null && raider.DistanceTo(thing.Centre) <= Tiles.ToPixels(InTiles + LeewayForTheHostInTiles);
}
