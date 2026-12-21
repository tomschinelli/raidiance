using System;
using Godot;
using Raidiance.Connecting;

namespace Raidiance.Menus;

/// <summary>
/// The first screen of the game. The player types a name, and then hosts, joins a Host at an address, or quits.
/// </summary>
/// <remarks>
/// It also shows why the player is back, if a connection failed. It shows the version of the game, so that players who
/// cannot join each other can compare theirs. It only tells <see cref="Main"/> what the player chose.
/// <see cref="Remembered"/> keeps the name and the address.
/// </remarks>
public partial class MainMenu : CanvasLayer
{
    [Export] private LineEdit _name = null!;
    [Export] private LineEdit _address = null!;
    [Export] private Button _host = null!;
    [Export] private Button _join = null!;
    [Export] private Button _quit = null!;
    [Export] private Label _message = null!;
    [Export] private Label _version = null!;

    /// <summary>With the name of the player.</summary>
    public event Action<string>? HostChosen;

    /// <summary>With the name of the player and the address of the Host.</summary>
    public event Action<string, string>? JoinChosen;

    public event Action? QuitChosen;

    /// <summary>Why the player is back here, such as a refusal from the Host. Empty shows nothing.</summary>
    public string Message { get; set; } = "";

    /// <summary>The version of the game, as the Host compares it when someone joins.</summary>
    public string Version { get; set; } = "";

    private string Address => _address.Text.Trim();

    public override void _Ready()
    {
        (_name.Text, _address.Text) = Remembered.Load();
        _name.MaxLength = PartyNames.MostCharacters;

        _message.Text = Message;
        _message.Visible = Message.Length > 0;
        _version.Text = $"Version {Version}";
        _host.Pressed += Host;
        _join.Pressed += Join;
        _quit.Pressed += () => QuitChosen?.Invoke();
        _address.TextChanged += _ => AllowJoin();
        _address.TextSubmitted += _ => Join();
        AllowJoin();
    }

    private void AllowJoin() => _join.Disabled = Address.Length == 0;

    private void Host()
    {
        Remember();
        HostChosen?.Invoke(_name.Text);
    }

    private void Join()
    {
        if (Address.Length > 0)
        {
            Remember();
            JoinChosen?.Invoke(_name.Text, Address);
        }
    }

    private void Remember() => new Remembered(_name.Text, Address).Save();
}
