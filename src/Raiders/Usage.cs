namespace Raidiance.Raiders;

/// <summary>
/// What the E key does to an object, such as Switch. <see cref="UsePrompt"/> shows this name to the player.
/// </summary>
/// <remarks>
/// The sequence is important. If more than one object is in range, the E key uses the first Usage in this list.
/// </remarks>
public enum Usage
{
    /// <summary>A Downed Raider, which always comes first.</summary>
    Revive,
    Switch,
}
