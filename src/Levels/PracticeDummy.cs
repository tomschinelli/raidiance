using Godot;
using Raidiance.Enemies;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance.Levels;

/// <summary>
/// A dummy in the test Room with the grid of a Stalker or of an Elder Stalker, to try out Light on the grid without
/// being attacked. It stands still and never Strikes. Light reveals its grid, but does not hurt it. A Swing stops at it
/// and does nothing else.
/// </summary>
/// <remarks>
/// <para>It is a character, so the rules can tell who sees it. <see cref="EnemyGridDisplay"/> shows its grid.</para>
/// <para>The Host decides which cells Light reveals, with <see cref="PracticeDummyHost"/>.</para>
/// </remarks>
public partial class PracticeDummy : StaticBody2D, ICharacter, IAttackable
{
    [Export] private CollisionShape2D _body = null!;
    [Export] private EnemyGridDisplay _gridDisplay = null!;

    private EnemyGrid _grid = null!;

    // Only on the computer of the Host.
    private PracticeDummyHost? _host;

    /// <summary>How long normal Light takes to reveal the whole grid.</summary>
    [ExportGroup("Grid")]
    [Export] public float SecondsToReveal { get; private set; } = 14;

    [Export] private bool _hasElderGrid;

    public Vector2 Centre => GlobalPosition;

    public Vector2 ShownPosition => GlobalPosition;

    public float BodyRadius => ((CircleShape2D)_body.Shape).Radius;

    public float Aim => 0;

    public float FieldOfViewInDegrees => 0;

    public bool IsLightAverse => false;

    /// <inheritdoc cref="EnemyGrid.RevealedShare"/>
    public float RevealedShare => _grid.RevealedShare;

    /// <summary>For the checks, which compare it between the players.</summary>
    public byte[] GridAsBytes => _grid.ToBytes();

    public override void _Ready()
    {
        ICharacter.All.Add(this);
        IAttackable.All.Add(this);
        _grid = new EnemyGrid(_hasElderGrid ? StalkerPatterns.ElderStalker : StalkerPatterns.Stalker);
        _gridDisplay.Prepare(this, BodyRadius, _grid);
        _grid.LastCellRevealed += _gridDisplay.ShowWholeGridRevealed;
        // Only asked here: once the connection to the host has ended, this computer takes the host's id.
        if (Multiplayer.IsServer())
        {
            _host = new PracticeDummyHost(this, _grid);
            Multiplayer.PeerConnected += _host.TellLateJoiner;
        }
    }

    public override void _ExitTree()
    {
        if (_host is not null)
        {
            Multiplayer.PeerConnected -= _host.TellLateJoiner;
        }
    }

    public override void _PhysicsProcess(double delta) => _host?.RevealIfInLight((float)delta);

    // --- Messages ---

    public void HostTellsToChangeGrid(byte[] cells) => Rpc(MethodName.ChangeGrid, cells);

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ChangeGrid(byte[] cells) => _grid.TakeOverChangeFromHost(cells);

    /// <summary>Apart from a change, because nothing happens to the grid at this moment.</summary>
    public void HostTellsLateJoinerTheGrid(byte[] cells, long playerId) =>
        RpcId(playerId, MethodName.StartWithGrid, cells);

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void StartWithGrid(byte[] cells)
    {
        _grid.TakeOverForLateJoiner(cells);
        _gridDisplay.ShowRevealedCellsAtOnce();
    }
}
