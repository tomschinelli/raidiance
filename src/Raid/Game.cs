using System;
using System.Linq;
using Godot;
using Raidiance.Enemies;
using Raidiance.Levels;
using Raidiance.Menus;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance;

/// <summary>
/// One Raid: the Level and the Raiders in it. <see cref="Main"/> makes it when the Raid starts.
/// </summary>
/// <remarks>
/// <para>The computer of the Host runs the rules. It makes the shared objects for them:
/// <see cref="Sight.LevelOverseer"/>, <see cref="Enemies.Paths"/> and <see cref="Enemies.StrikeTurns"/>. The other
/// computers do not have these objects. They only show the results that the Host sends.</para>
/// <para><see cref="RaidEnding"/> decides when the Party wins or loses. This class then tells all computers the
/// <see cref="RaidResult"/>, and <see cref="RaidResultNotice"/> shows it. From then on, nobody can be hurt and nobody can
/// join. A moment later, this class tells <see cref="Main"/> that the Party can go back to the
/// <see cref="Lobby"/>.</para>
/// <para>The Boss does not exist yet. In debug builds, the Host pushes F4 to defeat it.</para>
/// <para><see cref="RaidMenu"/> lies over the Raid on each computer, and each computer has a <see cref="PartyList"/>.</para>
/// <para>When the Raid ends and the Party goes back to the <see cref="Lobby"/>, <see cref="Main"/> puts the Raid aside
/// first and removes it a moment later.</para>
/// <para>Each node in the Level can find this node with <see cref="Game.Of"/>.</para>
/// </remarks>
public partial class Game : Node
{
    // A stand-in for the Boss, only in debug builds.
    private const Key DefeatBossKey = Key.F4;

    /// <summary>Only the host sends it: the Raid has a result now.</summary>
    public event Action? ResultDecided;

    /// <summary>Only the host sends it: everyone has seen the result for long enough.</summary>
    public event Action<RaidResult>? ResultSeen;

    /// <summary>The player at this computer chose to leave the Raid.</summary>
    public event Action? LeaveChosen;

    /// <summary>The Host at this computer chose to end the Raid and to bring the Party back to the Lobby.</summary>
    public event Action? BackToLobbyChosen;

    [Export] private RaiderSpawner _raiders = null!;
    [Export] private RaidMenu _menu = null!;

    /// <summary>Whether Stalkers attack a Raider one at a time rather than all at once. Only to change by trying it out.</summary>
    [Export] private bool _stalkersTakeTurns = true;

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

    private Func<long, string> _nameOf = null!;

    private readonly RaidResultNotice _resultNotice = new() { Name = nameof(RaidResultNotice) };

    /// <summary>Only the host has it.</summary>
    private RaidEnding? _ending;

    /// <summary>Only the host has it, because only the host runs the rules.</summary>
    public LevelOverseer? LevelOverseer { get; private set; }

    /// <summary>Only the host has them, and all Enemies share them.</summary>
    public Paths? Paths { get; private set; }

    /// <summary>Only the host has it; it decides who may attack which Raider.</summary>
    public StrikeTurns? StrikeTurns { get; private set; }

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

    public override void _Ready()
    {
        _menu.LeaveChosen += () => LeaveChosen?.Invoke();
        _menu.BackToLobbyChosen += () => BackToLobbyChosen?.Invoke();
        AddChild(_resultNotice);
        AddChild(new PartyList(_nameOf) { Name = nameof(PartyList) });
        if (Multiplayer.IsServer())
        {
            RunRules();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_ending is null || _ending.IsOver)
        {
            return;
        }

        _ending.Tick(Raider.All.Members(GetTree()), (float)delta);
        if (_ending.Result is not { } result)
        {
            return;
        }

        if (!IsDecided)
        {
            Rpc(MethodName.ShowResult, (int)result);
            ResultDecided?.Invoke();
        }

        if (_ending.IsOver)
        {
            ResultSeen?.Invoke(result);
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (OS.IsDebugBuild() && @event is InputEventKey { Keycode: DefeatBossKey, Pressed: true, Echo: false })
        {
            DefeatBoss();
        }
    }

    /// <summary>For the host only: the Party wins, unless the Raid already has a result.</summary>
    // PROTOTYPE: GDScript cannot ask the rules itself.
    public bool PrototypeSees(Node viewer, Node other) =>
        LevelOverseer?.Sees((ICharacter)viewer, (ICharacter)other) ?? false;

    public bool PrototypeIsInLight(Vector2 spot) => LevelOverseer?.IsInLastingLight(spot) ?? false;

    public bool PrototypeIsClear(Vector2 from, Vector2 to) => LevelOverseer?.IsClear(from, to) ?? false;

    public void DefeatBoss() => _ending?.DefeatBoss();

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowResult(int result)
    {
        Result = (RaidResult)result;
        _resultNotice.Show((RaidResult)result);
    }

    private void RunRules()
    {
        var surroundings = new LevelSurroundings(this);
        LevelOverseer = new LevelOverseer(surroundings);
        Paths = new Paths(surroundings);
        StrikeTurns = new StrikeTurns(_stalkersTakeTurns);
        _raiders.SpawnParty();
        _ending = new RaidEnding();
        AddChild(new SteadyHurt { Name = nameof(SteadyHurt), LevelOverseer = LevelOverseer });

        if (OS.IsDebugBuild())
        {
            AddChild(new LevelOverseerView { Name = nameof(LevelOverseerView), LevelOverseer = LevelOverseer });
        }
    }
}
