using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace Raidiance.Connecting;

/// <summary>
/// Opens the port of the Host in the router, and closes it again when hosting stops. The router is slow, so this
/// works on another thread and the Lobby stays usable.
/// </summary>
/// <remarks>
/// <para><see cref="PartyConnection"/> owns it. The main thread asks for the answer with <see cref="TakeAnswer"/>, so
/// no Godot object is touched on the other thread by this class.</para>
/// <para>The Host may stop before the router has answered. Then the port still opens a moment later, and this class
/// closes it at once after. An answer that comes after the stop is dropped.</para>
/// </remarks>
public sealed class PortOpening(IRouter router, int port)
{
    private readonly ConcurrentQueue<RouterAnswer> _answers = new();
    private Task _opening = Task.CompletedTask;
    private Task _closing = Task.CompletedTask;
    private volatile bool _stopped;
    private volatile bool _isOpen;

    public void Start()
    {
        _opening = Task.Run(() =>
        {
            RouterAnswer answer;
            try
            {
                answer = router.Open(port);
            }
            catch (Exception error)
            {
                answer = new RouterAnswer(false, null, $"The router did not answer: {error.Message}");
            }

            _isOpen = answer.IsOpen;
            if (!_stopped)
            {
                _answers.Enqueue(answer);
            }
        });
    }

    /// <summary>The answer of the router, once, or nothing while the router has not answered.</summary>
    public RouterAnswer? TakeAnswer() => !_stopped && _answers.TryDequeue(out var answer) ? answer : null;

    /// <summary>Hosting stops. The port closes as soon as the router has finished opening it.</summary>
    public void Stop()
    {
        if (_stopped)
        {
            return;
        }

        _stopped = true;
        _closing = _opening.ContinueWith(_ =>
        {
            if (_isOpen)
            {
                try
                {
                    router.Close(port);
                }
                catch (Exception)
                {
                    // Nothing more to do: the router does not answer, and the game is leaving.
                }
            }
        });
    }

    /// <summary>For quitting: waits for the port to close, but not longer than the limit.</summary>
    /// <returns>Whether the port is closed.</returns>
    public bool WaitUntilClosed(TimeSpan limit) => _closing.Wait(limit);
}
