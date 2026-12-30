using System;
using Godot;

namespace Raidiance.Prototype;

/// <summary>PROTOTYPE. The kinds of Stalker, which one tells apart by their outline. Each one has its own Patterns.</summary>
public enum StalkerLook
{
    /// <summary>Slim and pointed, as the Stalker always was. It has a Pattern for the Lines.</summary>
    Dart,

    /// <summary>Broad, with two horns. It has a Pattern for the Ring.</summary>
    Horned,

    /// <summary>A star with five spikes. It has a Pattern for the Wedge.</summary>
    Star,

    /// <summary>Much larger, with a back full of spikes. It has a Pattern for each Banelamp.</summary>
    Big,
}

/// <summary>PROTOTYPE. What each <see cref="StalkerLook"/> looks like, and which Patterns it has.</summary>
/// <remarks>
/// No Pattern is the first Mode of its Banelamp, except one of the big Stalker. So nobody hits the right one by accident.
/// </remarks>
public static class StalkerLooks
{
    private static readonly Vector2[] DartBody =
        [new(15, 0), new(6, 7), new(-4, 13), new(-12, 9), new(-8, 0), new(-12, -9), new(-4, -13), new(6, -7)];
    private static readonly Vector2[] DartHead = [new(15, 0), new(9, 5), new(3, 4), new(3, -4), new(9, -5)];

    private static readonly Vector2[] HornedBody =
    [
        new(6, 4), new(8, 9), new(17, 8), new(9, 15), new(-5, 15), new(-11, 9),
        new(-11, -9), new(-5, -15), new(9, -15), new(17, -8), new(8, -9), new(6, -4),
    ];
    private static readonly Vector2[] HornedHead = [new(6, 4), new(-3, 5), new(-3, -5), new(6, -4)];

    private static readonly Vector2[] StarBody = Star(spikes: 5, outer: 17, inner: 6.5f);
    private static readonly Vector2[] StarHead = Star(spikes: 5, outer: 6, inner: 5);

    private static readonly Vector2[] BigBody =
    [
        new(15, 4), new(10, 10), new(3, 10), new(0, 16), new(-4, 10), new(-10, 13), new(-10, 6), new(-16, 5), new(-12, 0),
        new(-16, -5), new(-10, -6), new(-10, -13), new(-4, -10), new(0, -16), new(3, -10), new(10, -10), new(15, -4),
    ];
    private static readonly Vector2[] BigHead = [new(15, 4), new(5, 6), new(5, -6), new(15, -4)];

    public static float SizeOf(StalkerLook look) => look is StalkerLook.Big ? 1.7f : 1;

    /// <summary>A new one, still hidden and empty.</summary>
    public static Ward NewWardOf(StalkerLook look) => look switch
    {
        StalkerLook.Dart => new Ward(new WardPattern(BanelampKind.Lines, 2)),
        StalkerLook.Horned => new Ward(new WardPattern(BanelampKind.Ring, 2)),
        StalkerLook.Star => new Ward(new WardPattern(BanelampKind.Wedge, 1)),
        StalkerLook.Big => new Ward(
            new WardPattern(BanelampKind.Lines, 3), new WardPattern(BanelampKind.Ring, 4), new WardPattern(BanelampKind.Wedge, 0)),
        _ => throw new ArgumentOutOfRangeException(nameof(look)),
    };

    public static (Vector2[] Body, Vector2[] Head) OutlineOf(StalkerLook look) => look switch
    {
        StalkerLook.Dart => (DartBody, DartHead),
        StalkerLook.Horned => (HornedBody, HornedHead),
        StalkerLook.Star => (StarBody, StarHead),
        _ => (BigBody, BigHead),
    };

    public static Color ColourOf(StalkerLook look) => look switch
    {
        StalkerLook.Dart => new Color(0.36f, 0.24f, 0.5f),
        StalkerLook.Horned => new Color(0.55f, 0.16f, 0.1f),
        StalkerLook.Star => new Color(0.55f, 0.45f, 0.12f),
        _ => new Color(0.12f, 0.36f, 0.24f),
    };

    // --- Helpers ---

    /// <summary>With one spike to the front.</summary>
    private static Vector2[] Star(int spikes, float outer, float inner)
    {
        var points = new Vector2[2 * spikes];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = Vector2.FromAngle(index * Mathf.Pi / spikes) * (index % 2 == 0 ? outer : inner);
        }

        return points;
    }
}
