using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Levels;

namespace Raidiance.Raiders;

/// <summary>What E does to a thing; the prompt shows its name. When several are in reach, E prefers them in this order.</summary>
public enum Usage
{
    /// <summary>A Downed Raider, which always comes first.</summary>
    Revive,
    Switch,
}

/// <summary>Something a Raider can use with E when it is in reach.</summary>
public interface IUsable
{
    Vector2 Centre { get; }

    /// <summary>What E would do to it right now, or nothing.</summary>
    Usage? Offers { get; }

    /// <summary>For the host only, once it has chosen this.</summary>
    void Use();
}

/// <summary>Which one thing E acts on, and so the only one with a prompt.</summary>
public static class Reach
{
    private const float ReachInTiles = 1.5f;

    public static IUsable? Choose(Vector2 raider, IEnumerable<IUsable> things) => things
        .Where(thing => thing.Offers is not null && raider.DistanceTo(thing.Centre) <= Tiles.ToPixels(ReachInTiles))
        .OrderBy(thing => thing.Offers)
        .ThenBy(thing => raider.DistanceTo(thing.Centre))
        .FirstOrDefault();
}
