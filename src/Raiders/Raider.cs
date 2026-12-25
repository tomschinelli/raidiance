using Godot;
using Raidiance.Connecting;
using Raidiance.Shared;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// The character of a player. This class connects all parts of a Raider: movement, aim, Weapon, Health and
/// figure.
/// </summary>
/// <remarks>
/// <para>Each player sends their input to the Host. The Host moves the body and sends the position and the aim to all
/// players. <see cref="RaiderFigure"/> is the part that the players see. This class selects its
/// <see cref="RaiderPose"/>.</para>
/// <para><see cref="Hands"/> tells what the Raider holds, such as a <see cref="Levels.PortableLightSource"/>. While the
/// hands are full, the Raider cannot fire.</para>
/// <para>When the Health is empty, the Raider is Downed. The Host tells this to all players. The Raider then lies on the
/// floor, lets go of what they hold and blocks nothing. <see cref="RaiderControls"/> stops the input of the player.</para>
/// <para>A Downed Raider is a Usable: another Raider revives them. <see cref="Reviving"/> counts how long that Raider
/// holds E. The Host tells the progress to all players, but only the two Raiders see a <see cref="ReviveRing"/>.</para>
/// <para><see cref="RaidEnding"/> notices when all Raiders are Downed. After that, no Strike hurts a Raider.</para>
/// <para><see cref="PartyList"/> shows each player the other Raiders of the Party.</para>
/// <para><see cref="OwnPlayer"/> has the parts that are only for the player at this computer: the input, the camera and
/// the displays. Only the Raider of that player has it.</para>
/// </remarks>
public partial class Raider : CharacterBody2D, ICharacter, IUsable
{
    /// <summary>All Raiders in the Level, also those who are Downed.</summary>
    public static readonly Group<Raider> All = new("raiders");

    [Export] private RaiderFigure _figure = null!;
    [Export] private PackedScene _ownPlayerScene = null!;
    [Export] private Weapon _weapon = null!;

    private RaiderControls _controls = null!;
    private Game _game = null!;
    // Only on the computer of its player.
    private OwnPlayer? _ownPlayer;
    private readonly RaiderHealth _health = new();
    private readonly Reviving _reviving = new();
    private bool _isDowned;
    private long _revivesPlayerId;
    private uint _layersWhileStanding;

    /// <summary>The direction it faces according to the host, in radians.</summary>
    [Export] public float Aim { get; private set; }

    // PROTOTYPE, all four for prototype/weapon_modes.gd. NaN is to aim at the mouse.
    public int PrototypeStrikes { get; set; }
    public float PrototypeSpeed { get; set; } = 1;
    public bool PrototypeFiresShots { get; set; }
    public float PrototypeAim { get; set; } = float.NaN;

    // PROTOTYPE: jerks it so many pixels in all, most of them at once.
    public void PrototypeJerk(Vector2 pixels) => _jerk = pixels * 14;

    public void PrototypeMakeNoise(float tiles) => _weapon.PrototypeMakeNoise(tiles);

    private Vector2 _jerk;

    public Vector2 Centre => GlobalPosition;

    /// <summary>
    /// Whether it is Downed according to the host, who tells everyone, those who join late included. It is apart from
    /// the health, which only the owner is told.
    /// </summary>
    [Export]
    public bool IsDowned
    {
        get => _isDowned;
        private set
        {
            var hasChanged = value != _isDowned;
            _isDowned = value;
            // Whoever joins late is told before the Raider is ready.
            if (hasChanged && IsNodeReady())
            {
                LieDownOrStand();
            }
        }
    }

    /// <summary>
    /// The player whose Raider it revives according to the host, or 0. The host tells everyone, because all can see it
    /// at work.
    /// </summary>
    [Export]
    public long RevivesPlayerId
    {
        get => _revivesPlayerId;
        private set
        {
            var hasChanged = value != _revivesPlayerId;
            _revivesPlayerId = value;
            if (hasChanged && IsNodeReady())
            {
                ShowPose();
            }
        }
    }

    /// <summary>How far it is with that according to the host, from 0 to 1.</summary>
    [Export] public float ReviveProgress { get; private set; }

    public Usage? Offers => IsDowned ? Usage.Revive : null;

    /// <summary>What it holds, which everyone knows.</summary>
    public Hands Hands { get; } = new();

    /// <summary>Where this computer draws it, which can be a little off from where the host has it.</summary>
    public Vector2 ShownPosition => _figure.ShownPosition;

    /// <summary>Which way this computer draws it facing, in radians.</summary>
    public float ShownAim => _figure.ShownAim;

    public float FieldOfViewInDegrees => 360; // PROTOTYPE, was 160

    public bool IsLightAverse => false;

    /// <summary>
    /// Its health as a share of full. Only the host and the player who owns it know it, so that no one sees
    /// another's health.
    /// </summary>
    public float HealthFraction => _health.Fraction;

    /// <summary>The player whose Raider it is.</summary>
    public long PlayerId { get; private set; }

    // The same for everyone, because messages find their Raider by its path.
    public static string NameFor(long playerId) => playerId.ToString();

    public void Prepare(long playerId, Vector2 position)
    {
        PlayerId = playerId;
        Name = NameFor(playerId);
        Position = position;
        _controls = new RaiderControls(playerId, _health, _reviving);
    }

    /// <summary>
    /// For the host only: an Enemy's Strike hit it, from where the Enemy stood. Only its owner is told, but everyone
    /// learns if it is Downed now. Once the Raid has a result, it does nothing.
    /// </summary>
    public void TakeStrike(Vector2 from)
    {
        if (IsDowned || _game.IsDecided)
        {
            return;
        }

        _reviving.Cancel();
        // PROTOTYPE: a Strike shows and counts, but takes no Health.
        PrototypeStrikes++;
        IsDowned = _health.IsDowned;
        if (IsDowned)
        {
            Hands.LetGo();
        }

        RpcId(PlayerId, MethodName.Struck, _health.Fraction, from - GlobalPosition);
    }

    /// <summary>For the host only: this Raider begins to revive it.</summary>
    public void Use(Raider raider) => raider._reviving.Begin(this);

    public override void _Ready()
    {
        _game = Game.Of(this);
        ICharacter.All.Add(this);
        Raider.All.Add(this);
        IUsable.All.Add(this);
        _layersWhileStanding = CollisionLayer;
        _figure.Prepare(GlobalPosition, Aim);
        _weapon.Fired += _figure.ShowFiring;
        Hands.Changed += ShowPose;

        // Only asked here: once the connection to the host has ended, this computer takes the host's id.
        if (PlayerId == Multiplayer.GetUniqueId())
        {
            // Players can always make out their own Raider, even in Darkness.
            _figure.Material = null;
            _ownPlayer = _ownPlayerScene.Instantiate<OwnPlayer>();
            _ownPlayer.Prepare(this, _health);
            AddChild(_ownPlayer);
        }

        LieDownOrStand();
    }

    public override void _PhysicsProcess(double delta)
    {
        _ownPlayer?.SendInput();
        if (Multiplayer.IsServer())
        {
            _health.Tick((float)delta);
            TickReviving((float)delta);
            _controls.Tick((float)delta);
            Velocity = _controls.Velocity * PrototypeSpeed + _jerk;
            _jerk *= Mathf.Max(0, 1 - 14 * (float)delta);
            this.SlideUnlessStill();
            Aim = _controls.Aim;
            _weapon.Hold(_controls.TriggerHeld && !Hands.AreFull && PrototypeFiresShots, (float)delta);
        }
    }

    public override void _Process(double delta)
    {
        if (_ownPlayer is not null)
        {
            _figure.ShowAt(GlobalPosition, _ownPlayer.AimAtMouse());
        }
        else
        {
            _figure.GlideTo(GlobalPosition, Aim, (float)delta);
        }

        _figure.ShowMovement(Velocity, (float)delta);
        Hands.Tick((float)delta);
        _ownPlayer?.ShowFrame((float)delta);
    }

    /// <summary>For the host only.</summary>
    private void TickReviving(float seconds)
    {
        var downed = _reviving.Whom as Raider;
        if (downed is not null && !IsInstanceValid(downed))
        {
            // Their player left the game.
            _reviving.Cancel();
        }

        if (_reviving.Tick(seconds))
        {
            downed!.StandUp();
        }

        RevivesPlayerId = (_reviving.Whom as Raider)?.PlayerId ?? 0;
        ReviveProgress = _reviving.Progress;
    }

    /// <summary>For the host only. Everyone sees it, but only its owner is told the health.</summary>
    private void StandUp()
    {
        _health.Revive();
        IsDowned = false;
        RpcId(PlayerId, MethodName.Revived, _health.Fraction);
    }

    /// <summary>Only a standing Raider blocks movement and Shots.</summary>
    private void LieDownOrStand()
    {
        CollisionLayer = IsDowned ? 0 : _layersWhileStanding;
        ShowPose();
        _ownPlayer?.ShowDowned(IsDowned);
    }

    private void ShowPose() => _figure.ShowPose(this switch
    {
        { IsDowned: true } => RaiderPose.Downed,
        { RevivesPlayerId: not 0 } => RaiderPose.Reviving,
        { Hands.AreFull: true } => RaiderPose.Carrying,
        _ => RaiderPose.HoldingWeapon,
    });

    // Sent every physics tick, so a lost message is made up for by the next one.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered, TransferChannel = PartyConnection.InputChannel)]
    private void Steer(Vector2 move, float aim, bool triggerHeld)
    {
        if (Multiplayer.IsServer())
        {
            _controls.Steer(Multiplayer.GetRemoteSenderId(), move, aim, triggerHeld);
        }
    }

    // Only the owner is sent it. The host's own Raider is "sent" it too, which is why it is local as well.
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Struck(float healthFraction, Vector2 towards)
    {
        _health.Set(healthFraction);
        _ownPlayer?.ShowStrike(towards);
    }

    // Only the owner is sent it, like a Strike.
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Revived(float healthFraction) => _health.Set(healthFraction);

    // Reliable like the press, so that the two arrive in the order in which the player did them.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void ReleaseUse()
    {
        if (Multiplayer.IsServer() && _controls.IsOwner(Multiplayer.GetRemoteSenderId()))
        {
            _reviving.Cancel();
        }
    }

    // The host's own E press arrives here too, with the host's id as the sender.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable,
        TransferChannel = PartyConnection.InputChannel)]
    private void Use(NodePath chosen, int usage)
    {
        if (Multiplayer.IsServer()
            && _controls.MayUse(Multiplayer.GetRemoteSenderId())
            && GetNodeOrNull(chosen) is IUsable thing and Node node
            && IUsable.All.Has(node)
            && Hands.MayUse(GlobalPosition, thing, (Usage)usage))
        {
            Hands.Use(this, thing);
        }
    }
}
