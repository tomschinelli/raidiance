using System;
using Godot;
using Raidiance.Connecting;
using Raidiance.Menus;

namespace Raidiance;

/// <summary>
/// The top node of the program. It shows one screen at a time: the main menu, the Lobby or the Raid.
/// </summary>
/// <remarks>
/// <para><see cref="MainMenu"/> and <see cref="Lobby"/> tell it what the player chose. <see cref="Party"/> connects the
/// players and tells it when the Host starts the Raid. <see cref="Game"/> is the Raid.</para>
/// <para><see cref="LaunchOptions"/> can skip the menu and the Lobby. Then a problem with the connection stops the
/// program, because the player did not come from a menu.</para>
/// </remarks>
public partial class Main : Node
{
    [Export] private PackedScene _menuScene = null!;
    [Export] private PackedScene _lobbyScene = null!;
    [Export] private PackedScene _gameScene = null!;
    [Export] private Party _party = null!;

    private Node? _screen;
    private bool _skipsMenu;

    public override void _Ready()
    {
        _party.RaidStarted += ShowRaid;
        _party.ConnectionLost += GiveUp;

        var options = LaunchOptions.Parse(OS.GetCmdlineUserArgs());
        _skipsMenu = options is not LaunchOptions.Menu;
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
    /// Collects garbage now, because if that happens a moment later, while Godot shuts down, it lets go of textures
    /// too late for Godot to free them, which it then logs as an error.
    /// </summary>
    public override void _ExitTree()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    private void Host(string ownName, Action thenShow)
    {
        var error = _party.Host(ownName, _skipsMenu);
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
        var error = _party.Join(ownName, address, _skipsMenu);
        if (error == Error.Ok)
        {
            thenShow();
        }
        else
        {
            GiveUp($"Could not join {address}: {error}");
        }
    }

    private void ShowMenu(string? message = null)
    {
        var menu = _menuScene.Instantiate<MainMenu>();
        menu.Message = message ?? "";
        menu.HostChosen += name => Host(name, thenShow: ShowLobby);
        menu.JoinChosen += (name, address) => Join(name, address, thenShow: ShowLobby);
        menu.QuitChosen += () => GetTree().Quit();
        Show(menu);
    }

    private void ShowLobby()
    {
        var lobby = _lobbyScene.Instantiate<Lobby>();
        lobby.Prepare(_party);
        lobby.LeaveChosen += () =>
        {
            _party.Leave();
            ShowMenu();
        };
        Show(lobby);
    }

    // The launch options start a Raid with the Host alone, whoever joins it later.
    private void ShowRaidOfOne() => ShowRaid(partySize: 1);

    private void ShowRaid(int partySize)
    {
        var game = _gameScene.Instantiate<Game>();
        game.Prepare(partySize);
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
        if (_skipsMenu)
        {
            GetTree().Quit(exitCode: 1);
        }
        else
        {
            ShowMenu(reason);
        }
    }
}
