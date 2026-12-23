using System;
using Godot;
using Raidiance.Connecting;
using Raidiance.Menus;

namespace Raidiance;

/// <summary>
/// The top node of the program. It shows one screen at a time: the main menu, the Lobby or the Raid.
/// </summary>
/// <remarks>
/// <para><see cref="MainMenu"/>, <see cref="Lobby"/> and <see cref="Game"/> tell it what the player chose. <see cref="PartyConnection"/>
/// connects the players and tells it when the Host starts or ends the Raid. <see cref="Game"/> is the Raid.</para>
/// <para>After a Raid, the Lobby shows at once. The old Raid stays behind it, put aside, until <see cref="PartyConnection"/>
/// says that no more messages about it can come.</para>
/// <para><see cref="LaunchOptions"/> can skip the menu and the Lobby. If the Party of the Host is in the Lobby, the
/// player goes there after all. While the Lobby is skipped, a problem with the connection stops the
/// program, because the player did not come from a menu. After the player has seen the menu or the Lobby, such a problem
/// shows the menu with the reason instead.</para>
/// </remarks>
public partial class Main : Node
{
    [Export] private PackedScene _menuScene = null!;
    [Export] private PackedScene _lobbyScene = null!;
    [Export] private PackedScene _gameScene = null!;
    [Export] private PartyConnection _connection = null!;

    private const string HostEndedRaid = "The host ended the Raid";

    private Node? _screen;
    private Game? _oldRaid;

    public override void _Ready()
    {
        _connection.LobbyJoined += ShowLobby;
        _connection.RaidStarted += ShowRaid;
        _connection.RaidEnded += ShowLobbyAfterRaid;
        _connection.OldRaidDone += RemoveOldRaid;
        _connection.ConnectionLost += GiveUp;

        var options = LaunchOptions.Parse(OS.GetCmdlineUserArgs());
        _connection.SkipsLobby = options is not LaunchOptions.Menu;
        switch (options)
        {
            case LaunchOptions.Menu:
                ShowMenu();
                break;
            case LaunchOptions.Host:
                Host(ownName: "", thenShow: ShowRaidOfOne);
                break;
            case LaunchOptions.Join(var address):
                Join(ownName: "", address, thenShow: ShowRaidOfOne);
                break;
            case LaunchOptions.Invalid(var reason):
                GiveUp(reason);
                break;
        }
    }

    /// <summary>
    /// Collects garbage now, before Godot shuts down. A moment later, it is too late for Godot to free the textures,
    /// and Godot logs that as an error.
    /// </summary>
    public override void _ExitTree()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    private void Host(string ownName, Action thenShow)
    {
        var error = _connection.Host(ownName);
        if (error == Error.Ok)
        {
            thenShow();
        }
        else
        {
            GiveUp(error == Error.CantCreate
                ? $"Could not host: UDP port {DirectConnection.UdpPort} is in use, maybe by another game that hosts"
                : $"Could not host: {error}");
        }
    }

    private void Join(string ownName, string address, Action thenShow)
    {
        var error = _connection.Join(ownName, address);
        if (error == Error.Ok)
        {
            thenShow();
        }
        else
        {
            GiveUp(error == Error.CantResolve ? PartyConnection.HostOutOfReach : $"Could not join {address}: {error}");
        }
    }

    private void Leave()
    {
        _connection.Leave();
        ShowMenu();
    }

    private void ShowMenu(string? message = null)
    {
        // Whoever sees the menu goes through the Lobby from now on, also after a launch option skipped it.
        _connection.SkipsLobby = false;
        RemoveOldRaid();
        var menu = _menuScene.Instantiate<MainMenu>();
        menu.Message = message ?? "";
        menu.Version = _connection.Version;
        menu.HostChosen += name => Host(name, thenShow: ShowLobby);
        menu.JoinChosen += (name, address) => Join(name, address, thenShow: ShowLobby);
        menu.QuitChosen += () => GetTree().Quit();
        Show(menu);
    }

    private void ShowLobbyAfterRaid(string message)
    {
        // It stays in the tree, where messages under way still find it.
        _oldRaid = _screen as Game;
        _oldRaid?.PutAside();
        _screen = null;
        ShowLobby(message);
    }

    private void RemoveOldRaid()
    {
        if (_oldRaid is not null)
        {
            RemoveChild(_oldRaid);
            _oldRaid.QueueFree();
            _oldRaid = null;
        }
    }

    private void ShowLobby() => ShowLobby(message: "");

    private void ShowLobby(string message)
    {
        var lobby = _lobbyScene.Instantiate<Lobby>();
        lobby.Message = message;
        lobby.Prepare(_connection);
        lobby.LeaveChosen += Leave;
        Show(lobby);
    }

    // The launch options start a Raid with the Host alone, whoever joins it later.
    private void ShowRaidOfOne() => ShowRaid(partySize: 1);

    private void ShowRaid(int partySize)
    {
        var game = _gameScene.Instantiate<Game>();
        game.Prepare(partySize, _connection.NameOf);
        game.LeaveChosen += Leave;
        game.ResultDecided += _connection.StopJoining;
        game.ResultSeen += result => _connection.EndRaid(result.InWords());
        // A result stands, also if the Host does not wait until everyone has seen it.
        game.BackToLobbyChosen += () => _connection.EndRaid(game.Result?.InWords() ?? HostEndedRaid);
        Show(game);
    }

    // At once, because the Raiders that the host sends next have to find the Raid.
    private void Show(Node screen)
    {
        if (_screen is not null)
        {
            RemoveChild(_screen);
            _screen.QueueFree();
        }

        _screen = screen;
        AddChild(screen);
    }

    private void GiveUp(string reason)
    {
        GD.PrintErr(reason);
        if (_connection.SkipsLobby)
        {
            GetTree().Quit(exitCode: 1);
        }
        else
        {
            ShowMenu(reason);
        }
    }
}
