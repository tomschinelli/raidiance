using System;
using System.Linq;
using Godot;
using Raidiance.Levels;
using Raidiance.Menus;
using Raidiance.Prototype;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance;

/// <summary>
/// One Raid, as each computer in the Party has it: the Level, the Raiders in it, the <see cref="RaidMenu"/> and the
/// <see cref="PartyList"/>. <see cref="Main"/> makes it when the Raid starts.
/// </summary>
/// <remarks>
/// <para><see cref="GameHost"/> has the rules and ends the Raid. Only the computer of the Host has it. The other
/// computers only show the results that the Host sends.</para>
/// <para>The Boss does not exist yet. In debug builds, the Host pushes F4 to defeat it.</para>
/// <para>When the Party goes back to the <see cref="Lobby"/>, <see cref="Main"/> puts the Raid aside first and removes
/// it a moment later.</para>
/// </remarks>
public partial class Game : Node
{
    // A stand-in for the Boss, only in debug builds.
    private const Key DefeatBossKey = Key.F4;

    [Export] private RaiderSpawner _raiders = null!;
    [Export] private RaidMenu _menu = null!;

    /// <summary>PROTOTYPE. What the Host can adjust, which counts for everyone.</summary>
    [Export] public PrototypeOptions Options { get; private set; } = null!;

    /// <summary>PROTOTYPE. The panel that shows them.</summary>
    [Export] public OptionsPanel OptionsPanel { get; private set; } = null!;

    /// <summary>PROTOTYPE. All Enemies come from it.</summary>
    [Export] public EnemyRounds EnemyRounds { get; private set; } = null!;

    /// <summary>Whether Stalkers attack a Raider one at a time rather than all at once. Only to change by trying it out.</summary>
    [Export] private bool _stalkersTakeTurns = true;

    /// <summary>Only on the computer of the Host: the Raid has a result now.</summary>
    public event Action? ResultDecided;

    /// <summary>Only on the computer of the Host: everyone has seen the result for long enough.</summary>
    public event Action<RaidResult>? ResultSeen;

    /// <summary>The player at this computer chose to leave the Raid.</summary>
    public event Action? LeaveChosen;

    /// <summary>The Host at this computer chose to end the Raid and to bring the Party back to the Lobby.</summary>
    public event Action? BackToLobbyChosen;

    private readonly RaidResultNotice _resultNotice = new() { Name = nameof(RaidResultNotice) };
    private Func<long, string> _nameOf = null!;

    /// <summary>Only on the computer of the Host. It has the rules, for whoever in the Raid needs them.</summary>
    public GameHost? Host { get; private set; }

    /// <summary>What is in the Level, which every computer has. A Swing asks it for the walls.</summary>
    public ISurroundings Surroundings { get; private set; } = null!;

    /// <summary>
    /// The rules on Light and sight. The Host decides with them. Every other computer only asks what its own Raider
    /// sees.
    /// </summary>
    public LevelOverseer LevelOverseer { get; private set; } = null!;

    /// <summary>
    /// How many Raiders the Party had when the Raid started. Everyone has the same number, and it stays the same when
    /// Raiders leave.
    /// </summary>
    public int PartySize { get; private set; }

    /// <summary>Whether the player at this computer has the <see cref="RaidMenu"/> in front of the Raid.</summary>
    public bool IsMenuOpen => _menu.IsOpen;

    /// <summary>How the Raid ended according to the host, who tells everyone, or nothing while it goes on.</summary>
    public RaidResult? Result { get; private set; }

    /// <summary>Whether the Raid has a <see cref="Result"/>. From then on, nobody can be hurt and nobody can join.</summary>
    public bool IsDecided => Result is not null;

    public override void _Ready()
    {
        _menu.LeaveChosen += () => LeaveChosen?.Invoke();
        _menu.BackToLobbyChosen += () => BackToLobbyChosen?.Invoke();
        AddChild(_resultNotice);
        AddChild(new PartyList(_nameOf) { Name = nameof(PartyList) });
        Surroundings = new LevelSurroundings(this);
        LevelOverseer = new LevelOverseer(Surroundings);

        // Only asked here: once the connection to the host has ended, this computer takes the host's id.
        if (Multiplayer.IsServer())
        {
            Host = new GameHost(this, _stalkersTakeTurns);
            Host.ResultDecided += () => ResultDecided?.Invoke();
            Host.ResultSeen += result => ResultSeen?.Invoke(result);
            Host.StartRaid(_raiders);
        }
    }

    public override void _PhysicsProcess(double delta) => Host?.DecideAndEndRaid((float)delta);

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (OS.IsDebugBuild() && @event is InputEventKey { Keycode: DefeatBossKey, Pressed: true, Echo: false })
        {
            DefeatBossOnHost();
        }
    }

    /// <summary>The Game that this node is part of.</summary>
    public static Game Of(Node node)
    {
        for (var ancestor = node; ancestor is not null; ancestor = ancestor.GetParent())
        {
            if (ancestor is Game game)
            {
                return game;
            }
        }

        throw new InvalidOperationException($"{node.GetPath()} is not part of a Game");
    }

    /// <summary>To be called before it enters the tree, so that the whole Level can rely on it from the start.</summary>
    /// <param name="nameOf">The name of a player, which can arrive later than their Raider.</param>
    public void Prepare(int partySize, Func<long, string> nameOf)
    {
        PartySize = partySize;
        _nameOf = nameOf;
    }

    /// <summary>
    /// The Raid is over. Nothing in it happens, shows or sounds any more, but it is still there for messages about it
    /// that are under way.
    /// </summary>
    public void PutAside()
    {
        ProcessMode = ProcessModeEnum.Disabled;
        foreach (var child in GetChildren().OfType<CanvasItem>())
        {
            child.Hide();
        }

        // Each of them shows whether or not what it belongs to is hidden.
        foreach (var layer in FindChildren("*", nameof(CanvasLayer), recursive: true, owned: false).Cast<CanvasLayer>())
        {
            layer.Hide();
            // A message under way can still show one, such as the news that a Raider is Downed.
            layer.VisibilityChanged += layer.Hide;
        }

        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Public for the checks, which cannot reach <see cref="Host"/>.</summary>
    public void DefeatBossOnHost() => Host?.DefeatBoss();

    // --- Messages ---

    public void HostTellsToShowResult(RaidResult result) => Rpc(MethodName.ShowResult, (int)result);

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowResult(int result) => KeepAndShow((RaidResult)result);

    // --- Helpers ---

    private void KeepAndShow(RaidResult result)
    {
        Result = result;
        _resultNotice.Show(result);
    }
}
