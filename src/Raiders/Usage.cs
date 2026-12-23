namespace Raidiance.Raiders;

/// <summary>
/// What the E key does to an object, such as Switch. <see cref="UsePrompt"/> shows this name to the player.
/// </summary>
/// <remarks>
/// The sequence is important. If more than one object is in range, the E key uses the first Usage in this list. If the
/// <see cref="Hands"/> are full, the E key only lets go.
/// </remarks>
public enum Usage
{
    /// <summary>A Downed Raider, which always comes first. The player must hold E until it is done.</summary>
    Revive,
    /// <summary>Before Carry, so that a Raider can still switch what they put something down beside.</summary>
    Switch,
    Carry,
    /// <summary>Only for what the Raider already holds, so it never competes with the others.</summary>
    PutDown,
}
