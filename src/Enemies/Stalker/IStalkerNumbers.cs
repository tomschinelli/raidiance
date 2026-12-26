namespace Raidiance.Enemies;

/// <summary>
/// The numbers of a Stalker that a maker tunes. A different type of Stalker, such as an Elder Stalker, has the same
/// behavior with other numbers.
/// </summary>
/// <remarks>
/// <see cref="Stalker"/> has them as fields in the Inspector. <see cref="StalkerMind"/> and the classes of the behaviors
/// read them from it. The tests bring their own.
/// </remarks>
public interface IStalkerNumbers
{
    /// <summary>While it Wanders, Searches and Circles.</summary>
    float TilesPerSecond { get; }

    /// <summary>While it Chases, approaches to Strike and Retreats.</summary>
    float ChasingTilesPerSecond { get; }

    /// <summary>The wait before each Strike is a random time from this to <see cref="LongestWaitSeconds"/>.</summary>
    float ShortestWaitSeconds { get; }

    float LongestWaitSeconds { get; }

    /// <summary>How long it growls before it lunges, which is the time that a Raider has to step aside.</summary>
    float WindUpSeconds { get; }

    /// <summary>From how far away it lunges, between the centres.</summary>
    float ReachInTiles { get; }

    float LungeTilesPerSecond { get; }

    /// <summary>
    /// How far it lunges past where the Raider stood, to catch one who only backs off, but still close enough to Sense
    /// them after a miss.
    /// </summary>
    float LungePastThemInTiles { get; }

    /// <summary>How long an attack that hurts it stops it in its tracks.</summary>
    float StaggerSeconds { get; }

    /// <summary>How long it stays in the dark after Light hurt it, however long it took to get there.</summary>
    float RetreatSeconds { get; }

    /// <summary>The same after a Strike.</summary>
    float RetreatSecondsAfterStrike { get; }

    /// <summary>How much further from an attacker it goes than it was, if it can.</summary>
    float RetreatFurtherAwayInTiles { get; }

    /// <summary>How long it looks around once it is at the Sighting.</summary>
    float SearchSeconds { get; }
}
