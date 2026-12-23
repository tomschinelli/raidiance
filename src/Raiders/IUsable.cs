using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// Something that a Raider can use with the E key, such as a <see cref="Levels.LightSource"/> with a switch or a Downed
/// <see cref="Raider"/>. A class must implement this interface to become a Usable.
/// </summary>
/// <remarks>
/// <see cref="Hands"/> selects the Usable, and <see cref="UsePrompt"/> shows it to the player.
/// </remarks>
public interface IUsable
{
    /// <summary>All Usables in the Level.</summary>
    public static readonly Group<IUsable> All = new("usables");

    Vector2 Centre { get; }

    /// <summary>What E would do to it right now, or nothing.</summary>
    Usage? Offers { get; }

    /// <summary>For the host only, once this Raider may use it.</summary>
    void Use(Raider raider);
}
