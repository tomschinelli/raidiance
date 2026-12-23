using System;
using System.Collections.Concurrent;
using System.Threading;

namespace Raidiance.Connecting;

/// <summary>
/// Opens the port of the Host in the router, and closes it again when hosting stops. The router is slow, so this
/// works on another thread and the Lobby stays usable.
/// </summary>
/// <remarks>
/// <para><see cref="InternetAccess"/> makes a new one each time the Host agrees. All of them share the same
/// <see cref="RouterCalls"/>, so that their requests to the router never overlap. <see cref="InternetAccess"/> collects
/// the answer with <see cref="TakeAnswer"/>, because only the main thread may change what the Lobby shows.</para>
/// <para>The Host may stop before the router has answered. If the game still looks for the router, the port stays as it
/// is. If the router already opens the port, this class closes it immediately after that. This class drops an answer
/// that comes after the stop.</para>
/// </remarks>
public sealed class PortOpening(IRouter router, int port, RouterCalls calls)
{
    private readonly ConcurrentQueue<RouterAnswer> _answers = new();
    private readonly CancellationTokenSource _stopping = new();

    // Only the router calls use it, and they run one after the other.
    private bool _isOpen;

    public void Start() => calls.Add(Open);

    /// <summary>The answer of the router, once, or nothing while the router has not answered.</summary>
    public RouterAnswer? TakeAnswer() => !_stopping.IsCancellationRequested && _answers.TryDequeue(out var answer) ? answer : null;

    /// <summary>Hosting stops. The port does not open any more, or closes as soon as the router has opened it.</summary>
    public void Stop()
    {
        if (!_stopping.IsCancellationRequested)
        {
            _stopping.Cancel();
            calls.Add(Close);
        }
    }

    private void Open()
    {
        // The Host stopped while an earlier call still ran.
        if (_stopping.IsCancellationRequested)
        {
            return;
        }

        RouterAnswer answer;
        try
        {
            answer = router.Open(port, _stopping.Token);
        }
        catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
        {
            return;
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
