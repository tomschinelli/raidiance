using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Raidiance.Connecting;

namespace Raidiance.Tests.Multiplayer;

/// <summary>
/// Plays the Host in router.py: hosts again and again from the menu, each time with another router, and reports what the
/// Lobby says. In the last visit, it starts two Raids and comes back to the Lobby after each. In C#, because only that can put a fake router into the game.
/// </summary>
public partial class RouterProbe : Node
{
    // The router says that it has this address. It is only for examples in documents, and nobody ever has it.
    private const string Public = "198.51.100.7";
    private const string SharedByProvider = "100.64.1.2";

    // Where the Port Check knocks: at this game, as if the router sent the port back, or where nobody answers.
    private const string ThisGame = "127.0.0.1";
    private const string Nobody = "10.255.255.1";

    private const double GiveUpAfter = 40;
    private const double RaidLasts = 1;
    private const int RaidsToPlay = 2;

    // The Host does the last thing as soon as the Lobby says the text. SAID and CALLS in router.py list what each visit must
    // lead to, so change them together.
    private static readonly (RouterAnswer Answer, string KnockAt, string Until, string ThenPress)[] Visits =
    [
        (new(true, Public, null), ThisGame, "Confirmed", "Leave"),
        (new(true, Public, null), Nobody, "Could not confirm", "Leave"),
        (new(true, Public, null), ThisGame, "Checking", "Leave"),
        (new(false, SharedByProvider, "Refused"), ThisGame, "will not help", "Leave"),
        (new(true, Public, null), ThisGame, "Checking", "Start"),
    ];

    private readonly FakeRouter _router = new();
    private Node _main = null!;
    private PartyConnection _connection = null!;
    private int _visit = -1;
    private double _running;
    private double _inRaid;
    private int _raidsPlayed;
    private string _lastReport = "";

    public override void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate();
        _connection = _main.GetNode<PartyConnection>("PartyConnection");
        _connection.Internet.Router = _router;
        AddChild(_main);
    }

    public override void _Process(double delta)
    {
        _running += delta;
        var screen = _main.GetChild(-1);
        Report(screen);
        if (_running > GiveUpAfter)
        {
            GetTree().Quit();
            return;
        }

        switch (screen.Name)
        {
            case "MainMenu":
                _visit++;
                _router.Answer = Visits[_visit].Answer;
                _connection.Internet.PortCheckAddress = Visits[_visit].KnockAt;
                Press(screen, "Host");
                break;
            case "Lobby" when Shown(screen, "RouterQuestion"):
                Press(screen, "RouterQuestion/Buttons/Yes");
                break;
            case "Lobby" when _raidsPlayed > 0:
                if (Text(screen, "RouterStatus").Contains("Confirmed"))
                {
                    AfterRaid(screen);
                }

                break;
            case "Lobby" when Text(screen, "RouterStatus").Contains(Visits[_visit].Until):
                Press(screen, Visits[_visit].ThenPress);
                break;
            case "Game":
                _inRaid += delta;
                if (_inRaid > RaidLasts)
                {
                    _inRaid = 0;
                    _raidsPlayed++;
                    screen.GetNode<Button>("Menu/Middle/Rows/BackToLobby").EmitSignal(BaseButton.SignalName.Pressed);
                }

                break;
        }
    }

    private void AfterRaid(Node lobby)
    {
        if (_raidsPlayed < RaidsToPlay)
        {
            Press(lobby, "Start");
        }
        else
        {
            GetTree().Quit();
        }
    }

    private void Report(Node screen)
    {
        var isLobby = screen.Name == "Lobby";
        var report = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["visit"] = _visit,
            ["screen"] = screen.Name.ToString(),
            ["names"] = _connection.Names.ToArray(),
            ["asked"] = isLobby && Shown(screen, "RouterQuestion"),
            ["status"] = isLobby ? Text(screen, "RouterStatus") : "",
            ["internet_address"] = isLobby ? Text(screen, "ForInternet/Address") : "",
            ["party_size"] = screen is Game game ? game.PartySize : 0,
        });
        if (report != _lastReport)
        {
            _lastReport = report;
            GD.Print("PROBE ", report);
        }
    }

    private static bool Shown(Node screen, string path) => Row<Control>(screen, path).IsVisibleInTree();

    private static string Text(Node screen, string path) => Shown(screen, path) ? Row<Label>(screen, path).Text : "";

    private static void Press(Node screen, string path) => Row<Button>(screen, path).EmitSignal(BaseButton.SignalName.Pressed);

    private static T Row<T>(Node screen, string path)
        where T : Node => screen.GetNode<T>($"Middle/Rows/{path}");
}
