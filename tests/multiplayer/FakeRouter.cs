using System;
using System.Threading;
using Godot;
using Raidiance.Connecting;

namespace Raidiance.Tests.Multiplayer;

/// <summary>
/// Stands in for the router of whoever runs check.py, so that no check touches the real one. It is slow, as a real one
/// is, and prints when each call begins and ends.
/// </summary>
public sealed class FakeRouter : IRouter
{
    private static readonly TimeSpan Slowness = TimeSpan.FromMilliseconds(300);

    public RouterAnswer Answer { get; set; } = new(true, null, null);

    public RouterAnswer Open(int port, CancellationToken stopped)
    {
        var answer = Answer;
        Pretend($"open {port}");
        return answer;
    }

    public void Close(int port) => Pretend($"close {port}");

    private static void Pretend(string call)
    {
        GD.Print($"ROUTER {call} begins");
        Thread.Sleep(Slowness);
        GD.Print($"ROUTER {call} ends");
    }
}
