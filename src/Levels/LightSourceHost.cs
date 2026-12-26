namespace Raidiance.Levels;

/// <summary>
/// The part of a switchable <see cref="LightSource"/> that is only on the computer of the Host. It switches the Light
/// Source for all players, and tells a player who joins late if it is on.
/// </summary>
/// <remarks>
/// A Light Source that is always on does not have this part. A <see cref="PortableLightSource"/> has
/// <see cref="PortableLightSourceHost"/> instead.
/// </remarks>
public sealed class LightSourceHost(LightSource lightSource)
{
    public void SwitchOnOrOff() => lightSource.HostTellsToSwitch(!lightSource.IsOn);

    /// <summary>Someone who joins later starts from the Level as it was set up, not as it was changed since.</summary>
    public void TellLateJoiner(long playerId) => lightSource.HostTellsToSwitch(lightSource.IsOn, playerId);
}
