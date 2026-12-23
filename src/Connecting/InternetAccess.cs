using System;

namespace Raidiance.Connecting;

/// <summary>What the Host knows about how friends on the internet can reach them.</summary>
/// <remarks>
/// <see cref="InternetAccess"/> makes it, and <see cref="Menus.Lobby"/> shows it in the words of
/// <see cref="RouterStatus"/>.
/// </remarks>
/// <param name="Answer">What the router answered.</param>
/// <param name="Check">How far the Port Check is.</param>
public sealed record InternetStatus(RouterAnswer Answer, PortCheckState Check);

/// <summary>
/// Helps friends on the internet to reach the Host. If the Host agrees, it opens the port in the router and then tries
/// whether friends can reach the port. It closes the port again when hosting stops.
/// </summary>
/// <remarks>
/// <para><see cref="PartyConnection"/> has one of these for as long as the game runs. <see cref="Menus.Lobby"/> asks it to
/// open the router and shows the answer, also when the Party comes back after a Raid.</para>
/// <para><see cref="PortOpening"/> speaks with the <see cref="IRouter"/>, and <see cref="PortCheck"/> does the Port
/// Check.</para>
/// </remarks>
public sealed class InternetAccess
{
    // Quitting waits at most this long. It covers a slow router that opens the port and then closes it again. A router
    // that does not answer at all can take longer, but then the game cannot close the port anyway.
    private static readonly TimeSpan RouterWaitLimit = TimeSpan.FromSeconds(10);

    private readonly RouterCalls _calls = new();
    private PortOpening? _opening;
    private PortCheck? _check;
    private bool _checkIsUseful = true;

    /// <summary>
    /// The router answered, or the Port Check began or finished, so the <see cref="Status"/> is new. It is not raised when
    /// the Raid starts or hosting stops. The <see cref="Status"/> changes then too, but the Lobby goes away soon.
    /// </summary>
    public event Action? StatusChanged;

    /// <summary>Whether the Host agreed to open the router since hosting began, whatever the router answered.</summary>
    public bool IsRouterAsked => _opening is not null;

    /// <summary>What the router answered, and how far the Port Check is. Nothing until the router has answered.</summary>
    public InternetStatus? Status { get; private set; }

    /// <summary>The router of the Host. Tests use a fake one, so that no check changes the real router.</summary>
    public IRouter Router { get; set; } = new UpnpRouter();

    /// <summary>
    /// Where the Port Check knocks instead of at the internet address. Only tests set it, so that they send nothing to
    /// the internet.
    /// </summary>
    public string? PortCheckAddress { get; set; }

    /// <summary>
    /// Asks the router to open the port. The answer comes in <see cref="Status"/>. The port stays open until
    /// <see cref="Stop"/>, also when the Raid starts.
    /// </summary>
    public void OpenRouter()
    {
        if (_opening is null)
        {
            _opening = new PortOpening(Router, DirectConnection.UdpPort, _calls);
            _opening.Start();
        }
    }

    /// <summary>To be called in each frame.</summary>
    public void Poll()
    {
        if (_opening?.TakeAnswer() is { } answer)
        {
            CheckPort(answer);
        }

        if (_check is { } check && Status is { } status)
        {
            check.Poll();
            if (check.State != PortCheckState.Running)
            {
                _check = null;
                Show(status.Answer, check.State);
            }
        }
    }

    /// <summary>For each connection that reaches the Host. It can be the one of the Port Check.</summary>
    public void HearKnock(long id) => _check?.HearKnock(id);

    /// <summary>The Raid starts. From then on, no one can join and no Lobby shows the result of the Port Check.</summary>
    public void StopPortCheck()
    {
        _checkIsUseful = false;
        if (_check is not null && Status is { } status)
        {
            _check.Stop();
            _check = null;
            Status = status with { Check = PortCheckState.NotPossible };
        }
    }

    /// <summary>The Raid is over, and others can join again. A Port Check that did not finish before starts again.</summary>
    public void ResumePortCheck()
    {
        _checkIsUseful = true;
        if (Status is (var answer, PortCheckState.NotPossible))
        {
            CheckPort(answer);
        }
    }

    /// <summary>Hosting stops, so the port closes. The Host can host again after that.</summary>
    public void Stop()
    {
        StopPortCheck();
        _checkIsUseful = true;
        _opening?.Stop();
        _opening = null;
        Status = null;
    }

    /// <summary>
    /// For quitting, after <see cref="Stop"/>. Waits until the router has closed the port, also for earlier hosting, but
    /// not forever.
    /// </summary>
    public void WaitForRouter() => _calls.WaitForAll(RouterWaitLimit);

    private void CheckPort(RouterAnswer answer)
    {
        if (!_checkIsUseful || answer.AddressKind != InternetAddressKind.Public)
        {
            Show(answer, PortCheckState.NotPossible);
            return;
        }

        _check = new PortCheck(PortCheckAddress ?? answer.InternetAddress!);
        Show(answer, PortCheckState.Running);
    }

    private void Show(RouterAnswer answer, PortCheckState check)
    {
        Status = new InternetStatus(answer, check);
        StatusChanged?.Invoke();
    }
}
