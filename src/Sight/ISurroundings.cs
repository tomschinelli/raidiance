using System.Collections.Generic;
using Godot;

namespace Raidiance.Sight;

/// <summary>
/// What the rules know about the Level: the Light Sources, and what blocks movement, Light and Line of Sight.
/// </summary>
/// <remarks>
/// <see cref="Levels.LevelSurroundings"/> gets this from the real Level. The tests use a simple replacement.
/// </remarks>
public interface ISurroundings
{
    IEnumerable<ILightSource> LightSources { get; }

    /// <summary>Whether something between the two casts Shadow; whatever <paramref name="from"/> lies in does not.</summary>
    bool IsLightBlocked(Vector2 from, Vector2 to);

    /// <summary>Whether something between the two blocks Line of Sight, which not all that casts Shadow does.</summary>
    bool IsLineOfSightBlocked(Vector2 from, Vector2 to);

    /// <summary>
    /// Everything that is in the way or casts Shadow right now, always in the same order. Characters do not count, as
    /// they walk on.
    /// </summary>
    IReadOnlyList<Obstacle> Obstacles { get; }
}
