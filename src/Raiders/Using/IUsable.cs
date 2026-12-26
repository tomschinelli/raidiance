using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// Something that a Raider can use with the use key, such as a <see cref="Levels.LightSource"/> with a switch or a Downed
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

    /// <summary>What the use key would do to it right now, or nothing.</summary>
    Usage? Offers { get; }

    /// <summary>For the host only, once this Raider may use it.</summary>
    void BeUsedBy(Raider raider);
}

/// <summary>
/// An object that a Raider can hold with both hands, such as a <see cref="Levels.PortableLightSource"/>. A Raider who
/// holds one cannot do other things with their hands.
/// </summary>
/// <remarks>
/// <see cref="Hands"/> keeps the object that a Raider holds. The object itself tells all players who holds it. While a
/// Raider holds it, it must offer nothing to the other Raiders.
/// </remarks>
public interface IHoldable : IUsable
{
    /// <summary>What the use key does to it for the Raider who holds it.</summary>
    Usage OffersItsHolder { get; }

    /// <summary>For the host only, and only through <see cref="HandsHost.LetGoIfHolding"/>: leaves the hands and stays on the spot.</summary>
    void BeLetGo();
}
