using System;
using System.Threading.Tasks;

namespace Raidiance.Connecting;

/// <summary>
/// The line in which all requests to the router wait. The router gets the next request only after the previous one has
/// ended, also when the Host stops and soon hosts again.
/// </summary>
/// <remarks>
/// <see cref="PortOpening"/> adds the requests. <see cref="PartyConnection"/> has one line for as long as the game
/// runs, and waits for its end when the player quits. Without the line, a late request to close the port could close
/// the port that the Host has just opened again.
/// </remarks>
public sealed class RouterCalls
{
    private Task _last = Task.CompletedTask;

    /// <summary>To be called on the main thread only. The call itself runs on another thread.</summary>
    public void Add(Action call) =>
        _last = _last.ContinueWith(_ => call(), TaskScheduler.Default);

    /// <summary>For quitting: waits until all calls have ended, but not longer than the limit.</summary>
    /// <returns>Whether all calls have ended.</returns>
    public bool WaitForAll(TimeSpan limit) => _last.Wait(limit);
}
