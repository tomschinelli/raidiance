using System.Linq;
using Godot;
using Raidiance.Levels;

namespace Raidiance.Sight;

/// <summary>
/// Who is exposed, who sees whom and where Light hurts, as decided by the host. Only the centre of a
/// character counts, and never how bright a screen looks.
/// It only answers questions about Light and sight: it never changes the Level or runs the Raid.
/// </summary>
public sealed class LevelOverseer(ISurroundings surroundings)
{
    public bool IsExposed(Vector2 spot) => surroundings.LightSources.Any(light => Reaches(light, spot));

    /// <summary>Whether it is in front of the viewer with nothing in the way, be it lit or not.</summary>
    public bool IsInLineOfSight(ICharacter viewer, Vector2 spot) =>
        IsInFieldOfView(viewer, spot) && !surroundings.IsLineOfSightBlocked(viewer.Centre, spot);

    /// <summary>Only someone who is both exposed and in the viewer's Line of Sight is seen.</summary>
    public bool Sees(ICharacter viewer, ICharacter other) =>
        IsInLineOfSight(viewer, other.Centre) && IsExposed(other.Centre);

    /// <summary>How strongly Light hurts the light-averse at this spot, as damage per second.</summary>
    public float HurtAt(Vector2 spot) =>
        surroundings.LightSources.Sum(light => HurtFrom(light, spot));

    /// <summary>The same for whoever this is, which is nothing at all for a Raider.</summary>
    public float HurtTo(ICharacter character) =>
        character.IsLightAverse ? HurtAt(character.Centre) : 0;

    /// <summary>How much a burst hurts whoever this is, all at once.</summary>
    public float HurtBy(Burst burst, ICharacter character) =>
        character.IsLightAverse
            ? FallOff(burst.Centre, burst.HurtRadiusInTiles, burst.HurtAtCentre, character.Centre)
            : 0;

    /// <summary>
    /// The one place that decides who Senses a noise. For now it carries through walls as a plain distance;
    /// noise that follows openings would replace only this.
    /// </summary>
    public bool CanSense(ICharacter listener, NoiseMade noise) =>
        listener.Centre.DistanceTo(noise.At) <= Tiles.ToPixels(noise.LoudnessInTiles);

    private static bool IsInFieldOfView(ICharacter viewer, Vector2 spot)
    {
        var offAim = Vector2.FromAngle(viewer.Aim).AngleTo(spot - viewer.Centre);
        return Mathf.RadToDeg(Mathf.Abs(offAim)) <= viewer.FieldOfViewInDegrees / 2;
    }

    private float HurtFrom(ILightSource light, Vector2 spot) =>
        IsWithinReach(light, spot) ? FallOff(light.Centre, light.HurtRadiusInTiles, light.HurtPerSecondAtCentre, spot) : 0;

    /// <summary>Strongest at the centre, nothing at the edge of the Hurt Radius, and nothing in Shadow.</summary>
    private float FallOff(Vector2 centre, float hurtRadiusInTiles, float atCentre, Vector2 spot)
    {
        var radius = Tiles.ToPixels(hurtRadiusInTiles);
        var distance = centre.DistanceTo(spot);
        return distance < radius && !surroundings.IsLightBlocked(centre, spot)
            ? atCentre * (1 - distance / radius)
            : 0;
    }

    private bool Reaches(ILightSource light, Vector2 spot) =>
        IsWithinReach(light, spot) && !surroundings.IsLightBlocked(light.Centre, spot);

    private static bool IsWithinReach(ILightSource light, Vector2 spot) =>
        light.Centre.DistanceTo(spot) <= Tiles.ToPixels(light.ReachInTiles) && IsWithinWidth(light, spot);

    private static bool IsWithinWidth(ILightSource light, Vector2 spot)
    {
        var offFacing = Vector2.FromAngle(light.Facing).AngleTo(spot - light.Centre);
        return Mathf.RadToDeg(Mathf.Abs(offFacing)) <= light.WidthInDegrees / 2;
    }
}
