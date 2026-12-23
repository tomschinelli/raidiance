using Godot;

namespace Raidiance.Sight;

/// <summary>
/// The values for how Darkness and Line of Sight look. Change them here to adjust the picture.
/// </summary>
/// <remarks>
/// Be careful: the rules also use the field of view of the Raider from this class.
/// </remarks>
public static class Look
{
    /// <summary>For Levels that do not set their own.</summary>
    public static readonly Color DefaultTwilight = new(0.04f, 0.0425f, 0.06f);

    public const float FieldOfViewInDegrees = 90;

    /// <summary>
    /// How far the sides fade, both inwards and outwards from the edge of the field of view. The rules cut
    /// off sharply at that edge, so someone just outside it still shows faintly; that is accepted.
    /// </summary>
    public const float SideSoftnessInDegrees = 34;

    /// <summary>Around the Raider's own centre, whichever way they face.</summary>
    public const float AlwaysSeenRadiusInTiles = 0.8f;

    /// <summary>How much of a lit area still glows outside Line of Sight, from 0 to 1.</summary>
    public const float GlowOutside = 0.18f;

    /// <summary>Dims everything outside Line of Sight, Twilight included; 0 is black.</summary>
    public const float BrightnessOutside = 0.5f;

    /// <summary>How much colour a Downed Raider still sees, from 0 for grey to 1. It changes no brightness.</summary>
    public const float ColourLeftWhileDowned = 0.15f;
}
