using System;
using System.Diagnostics;
using Godot;

namespace Raidiance.Connecting;

/// <summary>
/// How far the Port Check is. No state says that the port is closed, because the game cannot prove that.
/// </summary>
public enum PortCheckState
{
    /// <summary>The game does not check. It knows no public address to send to, or the Raid already runs.</summary>
    NotPossible,

    Running,

    /// <summary>The router sent the port to this PC.</summary>
    Confirmed,

    /// <summary>No answer came. Many routers never send back what comes from inside, also when the port is open.</summary>
    NotConfirmed,
}

/// <summary>
/// The Port Check: the game of the Host tries to reach itself through its internet address. If that works, the router
/// sends the port to this PC.
/// </summary>
/// <remarks>
/// <para>It knocks like a player who joins, with <see cref="DirectConnection"/>, because the game that hosts already
/// uses the port. Each connection has a random number, its id. <see cref="InternetAccess"/> reports each id that
/// reaches the Host, and only the id of this check confirms the port. An answer from a different PC does not
/// count.</para>
/// <para>The check never says which version it has. Thus, the Host never allows it to join, and it is never in the
/// Party.</para>
/// </remarks>
public sealed class PortCheck
{
    // A bit longer than DirectConnection tries. Only a different PC that answers makes it wait this long.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly Stopwatch _running = Stopwatch.StartNew();
    private readonly MultiplayerPeer _knocking;

    public PortCheck(string address) =>
        State = DirectConnection.Join(address, out _knocking) == Error.Ok
            ? PortCheckState.Running
            : PortCheckState.NotConfirmed;

    public PortCheckState State { get; private set; }

    /// <summary>To be called in each frame while the check runs.</summary>
    public void Poll()
    {
        if (State != PortCheckState.Running)
        {
            return;
        }

        _knocking.Poll();
        if (_knocking.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Disconnected
            || _running.Elapsed > Patience)
        {
            Finish(PortCheckState.NotConfirmed);
        }
    }

    /// <summary>For each connection that reaches the Host, before anyone knows who it is.</summary>
    public void HearKnock(long id)
    {
        if (State == PortCheckState.Running && id == _knocking.GetUniqueId())
        {
            Finish(PortCheckState.Confirmed);
        }
    }

    /// <summary>The Host left or started the Raid, and needs no answer any more.</summary>
    public void Stop()
    {
        if (State == PortCheckState.Running)
        {
            Finish(PortCheckState.NotConfirmed);
        }
    }

    private void Finish(PortCheckState state)
    {
        State = state;
        if (_knocking.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Disconnected)
        {
            _knocking.Close();
        }
    }
}
