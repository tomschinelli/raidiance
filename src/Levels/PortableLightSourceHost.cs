using Raidiance.Raiders;

namespace Raidiance.Levels;

/// <summary>
/// The part of a <see cref="PortableLightSource"/> that is only on the computer of the Host. It gives the Light Source to
/// a Raider or puts it down, for all players. It also tells a player who joins late who carries it or where it is.
/// </summary>
/// <remarks>
/// <see cref="HandsHost"/> decides before that if the Raider can pick it up, and when they let go of it.
/// </remarks>
public sealed class PortableLightSourceHost(PortableLightSource lightSource)
{
    public void PutInHandsOf(Raider raider) => lightSource.HostTellsToMoveToHands(raider);

    public void PutOnGround() => lightSource.HostTellsToMoveToGround(lightSource.Centre);

    /// <summary>Someone who joins later starts from the Level as it was set up, not as it was changed since.</summary>
    public void TellLateJoiner(long playerId)
    {
        if (lightSource.Carrier is { } carrier)
        {
            lightSource.HostTellsToMoveToHands(carrier, playerId);
        }
        else
        {
            lightSource.HostTellsToMoveToGround(lightSource.Centre, playerId);
        }
    }
}
