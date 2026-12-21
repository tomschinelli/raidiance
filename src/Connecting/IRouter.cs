namespace Raidiance.Connecting;

/// <summary>
/// What the router said when the game asked it to open a port. The Problem is only there when the port is not open.
/// </summary>
/// <param name="IsOpen">Friends on the internet can now reach the port, if the router has a public address.</param>
/// <param name="InternetAddress">The address of the router on the internet, when the router told it, also if the port is not open.
/// <see cref="AddressKind"/> tells whether it is a public one.</param>
/// <param name="Problem">Why the port is not open, in words for the player.</param>
public record RouterAnswer(bool IsOpen, string? InternetAddress, string? Problem)
{
    /// <summary>Whether friends can send to the <see cref="InternetAddress"/>.</summary>
    public InternetAddressKind AddressKind => Connecting.InternetAddress.KindOf(InternetAddress);
}

/// <summary>
/// The router of the Host, which can open a port for friends on the internet. The calls block for seconds, so
/// <see cref="PortOpening"/> calls them away from the main thread.
/// </summary>
/// <remarks>
/// <see cref="UpnpRouter"/> is the real one. Tests use a fake one, so that no check changes the real router.
/// </remarks>
public interface IRouter
{
    /// <summary>Asks the router to open the UDP port, and keeps the port open until <see cref="Close"/>.</summary>
    RouterAnswer Open(int port);

    /// <summary>Asks the router to close the port that <see cref="Open"/> opened.</summary>
    void Close(int port);
}
