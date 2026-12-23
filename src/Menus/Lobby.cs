using System;
using Godot;
using Raidiance.Connecting;

namespace Raidiance.Menus;

/// <summary>
/// The screen of the Lobby. It shows the names in the Party. The Host also sees the addresses for friends and the
/// button that starts the Raid. If the Raid must wait for a player, the Host sees that too. After a Raid, everyone sees
/// why it ended.
/// </summary>
/// <remarks>
/// <see cref="PartyConnection"/> has the names and starts the Raid. <see cref="LocalAddress"/> finds the address on the
/// local network. If the Host agrees, <see cref="InternetAccess"/> asks the router to open the port. The Lobby then
/// shows the internet address of the router and the <see cref="RouterStatus"/>.
/// </remarks>
public partial class Lobby : CanvasLayer
{
    [Export] private Label _message = null!;
    [Export] private Label _names = null!;
    [Export] private Control _forHost = null!;
    [Export] private Label _address = null!;
    [Export] private Button _copy = null!;
    [Export] private Control _forInternet = null!;
    [Export] private Label _internetAddress = null!;
    [Export] private Button _copyInternet = null!;
    [Export] private Control _routerQuestion = null!;
    [Export] private Button _routerYes = null!;
    [Export] private Button _routerNo = null!;
    [Export] private Label _routerStatus = null!;
    [Export] private Button _start = null!;
    [Export] private Label _waiting = null!;
    [Export] private Button _leave = null!;

    private PartyConnection _connection = null!;
    private string? _localAddress;

    public event Action? LeaveChosen;

    /// <summary>Why the Party is back here, such as that the Host ended the Raid. Empty shows nothing.</summary>
    public string Message { get; set; } = "";

    public void Prepare(PartyConnection connection) => _connection = connection;

    public override void _Ready()
    {
        _message.Text = Message;
        _message.Visible = Message.Length > 0;

        var isHost = Multiplayer.IsServer();
        _forHost.Visible = _start.Visible = isHost;
        if (isHost)
        {
            _localAddress = LocalAddress.Find();
            _address.Text = _localAddress ?? "none, this PC is on no network";
            _copy.Disabled = _localAddress is null;
            _copy.Pressed += () => Copy(_address, _copy);
            _copyInternet.Pressed += () => Copy(_internetAddress, _copyInternet);
            _routerYes.Pressed += AskRouter;
            _routerNo.Pressed += () => _routerQuestion.Visible = false;
            _connection.Internet.StatusChanged += ShowRouter;
            ShowRouter();
        }
        else
        {
            _routerQuestion.Visible = _routerStatus.Visible = _forInternet.Visible = false;
        }

        _start.Pressed += StartRaid;
        _leave.Pressed += () => LeaveChosen?.Invoke();
        _connection.NamesChanged += ShowNames;
        _connection.NamesChanged += ShowWaiting;
        ShowNames();
        ShowWaiting();
    }

    public override void _ExitTree()
    {
        _connection.NamesChanged -= ShowNames;
        _connection.NamesChanged -= ShowWaiting;
        _connection.Internet.StatusChanged -= ShowRouter;
    }

    private void StartRaid()
    {
        _connection.StartRaid();
        // If nobody is late, the Raid has already started, and this Lobby is gone.
        _start.Disabled = _connection.IsStartWaiting;
        ShowWaiting();
    }

    private void AskRouter()
    {
        _connection.Internet.OpenRouter();
        ShowRouter();
    }

    /// <summary>
    /// Asks about the router until the Host says yes. After a no, the question is gone from this Lobby, but the Lobby after
    /// the next Raid asks again.
    /// </summary>
    private void ShowRouter()
    {
        _routerStatus.Visible = _connection.Internet.IsRouterAsked;
        _routerQuestion.Visible = !_connection.Internet.IsRouterAsked;
        if (_connection.Internet.Status is not var (answer, check))
        {
            _routerStatus.Text = "Asking your router to open the port...";
            _forInternet.Visible = false;
            return;
        }

        _routerStatus.Text = RouterStatus.For(answer, check, DirectConnection.UdpPort, _localAddress);

        // Only a public one, because friends cannot use any other.
        _forInternet.Visible = answer.AddressKind == InternetAddressKind.Public;
        _internetAddress.Text = answer.InternetAddress ?? "";
    }

    private static void Copy(Label address, Button button)
    {
        DisplayServer.ClipboardSet(address.Text);
        button.Text = "Copied";
    }

    private void ShowNames() => _names.Text = string.Join('\n', _connection.Names);

    private void ShowWaiting()
    {
        _waiting.Visible = !_start.Visible || _connection.IsStartWaiting;
        _waiting.Text = _connection switch
        {
            { IsStartWaiting: true } => "Waiting for a player, then the Raid starts",
            { Names.Count: 0 } => "Connecting to the host...",
            _ => "Waiting for the host to start the Raid",
        };
    }
}
