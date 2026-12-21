using System.Collections.Generic;
using Godot;

namespace Raidiance.Sight;

/// <summary>What gives Light in a Level right now, and what is in its way.</summary>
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
