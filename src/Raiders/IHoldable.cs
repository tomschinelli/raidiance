namespace Raidiance.Raiders;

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
    /// <summary>What E does to it for the Raider who holds it.</summary>
    Usage OffersItsHolder { get; }

    /// <summary>For the host only, and only through <see cref="Hands.LetGo"/>: leaves the hands and stays on the spot.</summary>
    void LetGo();
}
