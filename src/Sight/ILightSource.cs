using Godot;
using Raidiance.Shared;

namespace Raidiance.Sight;

/// <summary>
/// What the rules know about a Light Source: its position, how far it shines, and how much it hurts.
/// </summary>
/// <remarks>
/// <see cref="Levels.LightSource"/> is a Light in the Level, and <see cref="Weapons.WeaponLight"/> is the short Light
/// of a Weapon. Each of them implements this interface. Thus, the same rules apply to all Light.
/// </remarks>
public interface ILightSource
{
    /// <summary>All Light Sources in the Level that are on. The others do not count for the rules.</summary>
    public static readonly Group<ILightSource> AllOn = new("light_sources");

    Vector2 Centre { get; }

    float ReachInTiles { get; }

    /// <summary>All round, unless it is a cone.</summary>
    Spread Spread => Spread.AllRound;

    /// <summary>Zero for Light that only reveals.</summary>
    float HurtRadiusInTiles { get; }

    /// <summary>Right at the centre, fading to nothing at the edge of the Hurt Radius.</summary>
    float HurtPerSecondAtCentre { get; }

    /// <summary>Whether it shines for a moment only, as the Light of a Weapon does.</summary>
    bool IsBrief => false;

    /// <summary>
    /// PROTOTYPE. Whether a Raider carries it around, as with a Lantern. The map of the Enemies leaves it out, because
    /// they would have to find all their paths anew all the time.
    /// </summary>
    bool MovesAllTheTime => false;

    /// <summary>PROTOTYPE. Whether its Light gets this far from its centre, unless something is in the way.</summary>
    bool Covers(Vector2 offset) => offset.Length() <= Tiles.ToPixels(ReachInTiles) && Spread.Covers(offset);
}
