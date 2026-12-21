using System.Threading;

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
/// The router of the Host, which can open a port for friends on the internet. Each call waits for the
/// router, which can take seconds. The main thread draws the game, so the picture would freeze for that time. Thus,
/// <see cref="PortOpening"/> makes the calls on another thread.
/// </summary>
/// <remarks>
/// <see cref="UpnpRouter"/> is the real one. Tests use a fake one, so that no check changes the real router.
/// </remarks>
public interface IRouter
{
    /// <summary>Asks the router to open the UDP port, and keeps the port open until <see cref="Close"/>.</summary>
    /// <param name="port">The UDP port.</param>
    /// <param name="stopped">
    /// Hosting has stopped. If the router has no request to open the port yet, it does not get one, and the call ends at
    /// once with an <see cref="System.OperationCanceledException"/>. Otherwise the call ends with the answer of the router.
    /// </param>
    RouterAnswer Open(int port, CancellationToken stopped);

    /// <summary>Asks the router to close the port that <see cref="Open"/> opened.</summary>
    void Close(int port);
}
