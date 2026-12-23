namespace Raidiance.Enemies;

/// <summary>
/// The one thing that a Stalker does at a moment.
/// </summary>
/// <remarks>
/// <see cref="StalkerMind"/> selects it. <see cref="Stalker"/> uses it to make the correct sound, and the debug view
/// shows it.
/// </remarks>
public enum StalkerActivity
{
    /// <summary>It knows of no Raider.</summary>
    Wandering,

    /// <summary>It goes to where it last saw or Sensed someone, or looks around there.</summary>
    Searching,

    /// <summary>It goes after the Raider it noticed. A short dash while it circles does not count.</summary>
    Chasing,

    Circling,

    /// <summary>It left the dark to come within reach of the Raider it noticed, to Strike them.</summary>
    Approaching,

    /// <summary>It stands still, about to lunge in a direction that no longer changes.</summary>
    WindingUp,

    Lunging,

    /// <summary>An attack has stopped it in its tracks, and it cannot move yet.</summary>
    Staggered,

    /// <summary>It was hurt or has just lunged and falls back into the dark, before it goes on with what it was after.</summary>
    Retreating,
}
