using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// Selects the one Usable that the E key uses. The Usable must be near the Raider.
/// </summary>
/// <remarks>
/// The computer of the player selects the Usable. The Host then does a second check. It permits a larger distance,
/// because the Raider can move before the message arrives. <see cref="Hands"/> asks this class only while the Raider
/// holds nothing.
/// </remarks>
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
