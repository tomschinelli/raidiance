using System;
using Godot;
using Raidiance.Connecting;

namespace Raidiance.Menus;

/// <summary>
/// The screen of the Lobby. It shows the names in the Party. The Host also sees the address for friends and the button
/// that starts the Raid.
/// </summary>
/// <remarks>
/// <see cref="PartyConnection"/> has the names and starts the Raid. <see cref="LocalAddress"/> finds the address. If the Host agrees, the Lobby asks the router to open the port
/// and shows the answer, or <see cref="RouterGuide"/> when that failed.
/// </remarks>
public partial class Lobby : CanvasLayer
{
    [Export] private Label _names = null!;
    [Export] private Control _forHost = null!;
    [Export] private Label _address = null!;
    [Export] private Button _copy = null!;
    [Export] private Control _routerQuestion = null!;
    [Export] private Button _routerYes = null!;
    [Export] private Button _routerNo = null!;
    [Export] private Label _routerStatus = null!;
    [Export] private Button _start = null!;
    [Export] private Label _waiting = null!;
    [Export] private Button _leave = null!;

    private PartyConnection _connection = null!;

    public event Action? LeaveChosen;

    public void Prepare(PartyConnection connection) => _connection = connection;

    public override void _Ready()
    {
        var isHost = Multiplayer.IsServer();
        _forHost.Visible = _start.Visible = isHost;
        _waiting.Visible = !isHost;
        if (isHost)
        {
            ShowAddress(LocalAddress.Find());
            _routerYes.Pressed += AskRouter;
            _routerNo.Pressed += () => _routerQuestion.Visible = false;
            _connection.RouterAnswered += ShowRouterAnswer;
        }
        else
        {
            _routerQuestion.Visible = false;
        }

        _routerStatus.Visible = false;

        _start.Pressed += _connection.StartRaid;
        _leave.Pressed += () => LeaveChosen?.Invoke();
        _connection.NamesChanged += ShowNames;
        ShowNames();
    }

    public override void _ExitTree()
    {
        _connection.NamesChanged -= ShowNames;
        _connection.RouterAnswered -= ShowRouterAnswer;
    }

    private void AskRouter()
    {
        _routerQuestion.Visible = false;
        _routerStatus.Visible = true;
        _routerStatus.Text = "Asking your router to open the port...";
        _connection.OpenRouter();
    }

    private void ShowRouterAnswer(RouterAnswer answer) => _routerStatus.Text = answer.IsOpen
        ? $"Your router opened UDP port {DirectConnection.UdpPort}."
        : $"Warning: {answer.Problem}.\n{RouterGuide.For(DirectConnection.UdpPort, LocalAddress.Find())}";

    private void ShowAddress(string? address)
    {
        _address.Text = address ?? "none, this PC is on no network";
        _copy.Disabled = address is null;
        _copy.Pressed += () =>
        {
            DisplayServer.ClipboardSet(address);
            _copy.Text = "Copied";
        };
    }

    private void ShowNames()
    {
        _names.Text = string.Join('\n', _connection.Names);
        _waiting.Text = _connection.Names.Count == 0
            ? "Connecting to the host..."
            : "Waiting for the host to start the Raid";
    }
}
