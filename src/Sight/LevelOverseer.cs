using System.Linq;
using Godot;
using Raidiance.Shared;

namespace Raidiance.Sight;

/// <summary>
/// The rules for Light and sight. This class tells who is in Light, who sees whom, who Senses whom, and where Light
/// hurts.
/// </summary>
/// <remarks>
/// <para>Only the Host uses it. The rules look only at the center of a character. They do not use the brightness of the
/// screen.</para>
/// <para>It only answers questions. It does not change the Level, and it does not control the Raid.
/// <see cref="ISurroundings"/> gives it the data about the Level.</para>
/// <para>To see its results in the game, push F3. See <see cref="LevelOverseerView"/>.</para>
/// </remarks>
public sealed class LevelOverseer(ISurroundings surroundings)
{
    public bool IsExposed(Vector2 spot) => surroundings.LightSources.Any(light => Reaches(light, spot));

    /// <summary>The same without the brief Light from Shots, which Enemies ignore when they pick where to go.</summary>
    public bool IsInLastingLight(Vector2 spot) =>
        surroundings.LightSources.Any(light => !light.IsBrief && Reaches(light, spot));

    /// <summary>Whether it is in front of the viewer with nothing in the way, be it lit or not.</summary>
    public bool IsInLineOfSight(ICharacter viewer, Vector2 spot) =>
        IsInFieldOfView(viewer, spot) && IsClear(viewer.Centre, spot);

    /// <summary>Whether nothing that blocks Line of Sight is between the two, whoever looks.</summary>
    public bool IsClear(Vector2 from, Vector2 to) => !surroundings.IsLineOfSightBlocked(from, to);

    /// <summary>Only someone who is both exposed and in the viewer's Line of Sight is seen.</summary>
    public bool Sees(ICharacter viewer, ICharacter other) =>
        IsInLineOfSight(viewer, other.Centre) && IsExposed(other.Centre);

    /// <summary>How strongly Light hurts the light-averse at this spot, as damage per second.</summary>
    public float HurtAt(Vector2 spot) =>
        surroundings.LightSources.Sum(light => HurtFrom(light, spot));

    /// <summary>Whether someone stepping from one spot to the other gets into a Hurt Radius.</summary>
    public bool IsStepIntoHurtRadius(Vector2 from, Vector2 to) => HurtAt(to) > 0 && HurtAt(from) == 0;

    /// <summary>How strongly Light hurts whoever this is, which is nothing at all for a Raider.</summary>
    public float HurtTo(ICharacter character) =>
        character.IsLightAverse ? HurtAt(character.Centre) : 0;

    /// <summary>How much a burst hurts whoever this is, all at once. Whoever it hit directly takes all of it.</summary>
    public float HurtBy(Burst burst, ICharacter character) =>
        !character.IsLightAverse ? 0
        : ReferenceEquals(character, burst.DirectHit) ? burst.HurtAtCentre
        : FallOff(burst.Centre, burst.HurtRadiusInTiles, burst.HurtAtCentre, character.Centre);

    /// <summary>
    /// The one place that decides who Senses a noise. For now it carries through walls as a plain distance;
    /// noise that follows openings would replace only this.
    /// </summary>
    public bool CanSense(ICharacter listener, NoiseMade noise) =>
        listener.Centre.DistanceTo(noise.At) <= Tiles.ToPixels(noise.LoudnessInTiles);

    /// <summary>Whether it Senses someone just by how close they are, wherever it looks and lit or not. Walls block it.</summary>
    public bool SensesNearby(ICharacter listener, ICharacter other, float withinTiles) =>
        listener.Centre.DistanceTo(other.Centre) <= Tiles.ToPixels(withinTiles)
        && IsClear(listener.Centre, other.Centre);

    private static bool IsInFieldOfView(ICharacter viewer, Vector2 spot)
    {
        var offAim = Vector2.FromAngle(viewer.Aim).AngleTo(spot - viewer.Centre);
        return Mathf.RadToDeg(Mathf.Abs(offAim)) <= viewer.FieldOfViewInDegrees / 2;
    }

    private float HurtFrom(ILightSource light, Vector2 spot) =>
        IsWithinReachAndSpread(light, spot) ? FallOff(light.Centre, light.HurtRadiusInTiles, light.HurtPerSecondAtCentre, spot) : 0;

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
        IsWithinReachAndSpread(light, spot) && !surroundings.IsLightBlocked(light.Centre, spot);

    private static bool IsWithinReachAndSpread(ILightSource light, Vector2 spot) =>
        light.Centre.DistanceTo(spot) <= Tiles.ToPixels(light.ReachInTiles) && light.Spread.Covers(spot - light.Centre);
}
