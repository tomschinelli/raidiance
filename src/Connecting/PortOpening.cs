using System;
using System.Collections.Concurrent;

namespace Raidiance.Connecting;

/// <summary>
/// Opens the port of the Host in the router, and closes it again when hosting stops. The router is slow, so this
/// works on another thread and the Lobby stays usable.
/// </summary>
/// <remarks>
/// <para><see cref="PartyConnection"/> makes a new one each time the Host agrees. All of them share the same
/// <see cref="RouterCalls"/>, so that their requests to the router never overlap. The main thread asks for the answer
/// with <see cref="TakeAnswer"/>, so no Godot object is touched on the other thread by this class.</para>
/// <para>The Host may stop before the router has answered. Then the port still opens a moment later, and this class
/// closes it at once after. An answer that comes after the stop is dropped.</para>
/// </remarks>
public sealed class PortOpening(IRouter router, int port, RouterCalls calls)
{
    private readonly ConcurrentQueue<RouterAnswer> _answers = new();
    private volatile bool _stopped;

    // Only the router calls use it, and they run one after the other.
    private bool _isOpen;

    public void Start() => calls.Add(Open);

    /// <summary>The answer of the router, once, or nothing while the router has not answered.</summary>
    public RouterAnswer? TakeAnswer() => !_stopped && _answers.TryDequeue(out var answer) ? answer : null;

    /// <summary>Hosting stops. The port closes as soon as the router has finished opening it.</summary>
    public void Stop()
    {
        if (!_stopped)
        {
            _stopped = true;
            calls.Add(Close);
        }
    }

    private void Open()
    {
        // The Host stopped while an earlier call still ran.
        if (_stopped)
        {
            return;
        }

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
        _answers.Enqueue(answer);
    }

    private void Close()
    {
        if (!_isOpen)
        {
            return;
        }

        try
        {
            router.Close(port);
        }
        catch (Exception)
        {
            // Nothing more to do: the router does not answer, and hosting has stopped.
        }
    }
}
