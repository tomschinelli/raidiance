using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// An object that a Raider can use with the E key, such as a <see cref="Levels.LightSource"/> with a switch. A class
/// must implement this interface to become a Usable.
/// </summary>
/// <remarks>
/// <see cref="UseRange"/> selects the object, and <see cref="UsePrompt"/> shows it to the player.
/// </remarks>
public interface IUsable
{
    Vector2 Centre { get; }

    /// <summary>What E would do to it right now, or nothing.</summary>
    Usage? Offers { get; }

    /// <summary>For the host only, once this Raider may use it.</summary>
    void Use(Raider raider);
}
