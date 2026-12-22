using Godot;
using Raidiance.Levels;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// The character of a player. This class connects all parts of a Raider: movement, aim, Weapon, Health, camera and
/// display.
/// </summary>
/// <remarks>
/// <para>Each player sends their input to the Host. The Host moves the body and sends the position and the aim to all
/// players. The figure is the part that the players see. Its position can be a small distance from the body.</para>
/// <para><see cref="Hands"/> tells what the Raider holds, such as a <see cref="Levels.PortableLightSource"/>. While the
/// hands are full, the Raider cannot fire.</para>
/// <para>Some parts are only for the player at this computer, such as <see cref="Crosshair"/>, <see cref="HealthHud"/>,
/// <see cref="UsePrompt"/> and <see cref="Sight.LineOfSight"/>.</para>
/// </remarks>
public partial class Raider : CharacterBody2D, ICharacter
{
    private static readonly StringName Standing = "legs_stand";
    private static readonly StringName Walking = "legs_walk";
    private static readonly StringName Holding = "hold";
    private static readonly StringName Firing = "fire";
    private static readonly StringName Carrying = "carry";

    // Kept, because a new one for every question in every tick is a lot of work for the garbage collector.
    private static readonly StringName MoveLeft = "move_left";
    private static readonly StringName MoveRight = "move_right";
    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName MoveDown = "move_down";
    private static readonly StringName FireAction = "fire";
    private static readonly StringName UseAction = "use";

    [Export] private Node2D _figure = null!;
    [Export] private TintedSprite _legs = null!;
    [Export] private TintedSprite _upperBody = null!;
    [Export] private Camera2D _camera = null!;
    [Export] private PackedScene _lineOfSightScene = null!;
    [Export] private Weapon _weapon = null!;
    [Export] private AudioListener2D _ears = null!;

    private RaiderControls _controls = null!;
    private LineOfSight? _lineOfSight;
    private UsePrompt? _usePrompt;
    private readonly RaiderHealth _health = new();
    private HealthHud? _healthHud;
    private Vector2 _shownPosition;
    private float _shownAim;
    private float _shownLegsDirection;

    /// <summary>The direction it faces according to the host, in radians.</summary>
    [Export] public float Aim { get; private set; }

    public Vector2 Centre => GlobalPosition;

    /// <summary>What it holds, which everyone knows.</summary>
    public Hands Hands { get; } = new();

    /// <summary>Where this computer draws it, which can be a little off from where the host has it.</summary>
    public Vector2 ShownPosition => _shownPosition;

    /// <summary>Which way this computer draws it facing, in radians.</summary>
    public float ShownAim => _shownAim;

    public float FieldOfViewInDegrees => Look.FieldOfViewInDegrees;

    public bool IsLightAverse => false;

    /// <summary>
    /// Its health as a share of full. Only the host and the player who owns it know it, so that no one sees
    /// another's health.
    /// </summary>
    public float HealthFraction => _health.Fraction;

    /// <summary>
    /// How many times the host has told this computer about its health. Only there for the multiplayer check, which
    /// makes sure that no one but the owner is ever told.
    /// </summary>
    public int HealthMessagesReceived { get; private set; }

    /// <summary>Which of the <see cref="RaiderColours"/> it wears.</summary>
    public int ColourNumber { get; private set; }

    private long PlayerId { get; set; }

    private bool IsOwn => PlayerId == Multiplayer.GetUniqueId();

    // The same for everyone, because messages find their Raider by its path.
    public static string NameFor(long playerId) => playerId.ToString();

    public void Prepare(long playerId, Vector2 position, int colourNumber)
    {
        PlayerId = playerId;
        Name = NameFor(playerId);
        Position = position;
        ColourNumber = colourNumber;
        _controls = new RaiderControls(playerId);
    }

    /// <summary>For the host only: an Enemy's Strike hit it, from where the Enemy stood. Only its owner is told.</summary>
    public void TakeStrike(Vector2 from)
    {
        _health.Strike();
        RpcId(PlayerId, MethodName.Struck, _health.Fraction, from - GlobalPosition);
    }

    public override void _Ready()
    {
        Groups.Characters.Add(this);
        _shownPosition = GlobalPosition;
        _shownAim = Aim;
        _shownLegsDirection = Aim;
        _legs.Tint = _upperBody.Tint = RaiderColours.Get(ColourNumber);
        _camera.Enabled = IsOwn;
        _weapon.Fired += () => _upperBody.Play(Firing);
        _upperBody.AnimationFinished += ShowHands;
        Hands.Changed += ShowHands;

        if (IsOwn)
        {
            // Players can always make out their own Raider, even in Darkness.
            _figure.Material = null;
            _lineOfSight = _lineOfSightScene.Instantiate<LineOfSight>();
            AddChild(_lineOfSight);
            AddChild(new Crosshair { Name = nameof(Crosshair) });
            _usePrompt = new UsePrompt { Name = nameof(UsePrompt) };
            AddChild(_usePrompt);
            _healthHud = new HealthHud(_health) { Name = nameof(HealthHud) };
            AddChild(_healthHud);
            // Sounds fade with distance in the Level, which the camera's zoom would change.
            _ears.MakeCurrent();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsOwn)
        {
            var move = Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown);
            RpcId(MultiplayerPeer.TargetPeerServer, MethodName.Steer, move, AimAtMouse(), Input.IsActionPressed(FireAction));
        }

        if (Multiplayer.IsServer())
        {
            _health.Tick((float)delta);
            Velocity = _controls.Velocity;
            this.SlideUnlessStill();
            Aim = _controls.Aim;
            _weapon.Hold(_controls.TriggerHeld && !Hands.AreFull, (float)delta);
        }
    }

    public override void _Process(double delta)
    {
        if (_healthHud is not null && !Multiplayer.IsServer())
        {
            // The host's rules, run between its messages.
            _health.Tick((float)delta);
        }

        if (IsOwn)
        {
            _shownPosition = GlobalPosition;
            _shownAim = AimAtMouse();
            ApplyZoom();
        }
        else
        {
            _shownPosition = Smoothing.Position(_shownPosition, GlobalPosition, (float)delta);
            _shownAim = Smoothing.Angle(_shownAim, Aim, (float)delta);
        }

        _figure.GlobalPosition = _shownPosition;
        _upperBody.GlobalRotation = _shownAim;
        ShowLegs((float)delta);
        _lineOfSight?.LookFrom(_shownPosition, _shownAim);
        Hands.Tick((float)delta);
        OfferUse();
    }

    private void OfferUse()
    {
        // Not IsOwn: once the connection to the host has ended, this computer takes the host's id, so the
        // host's Raider would count as own too. Only the Raider that was own from the start has a prompt.
        if (_usePrompt is null)
        {
            return;
        }

        var chosen = Hands.Choose(GlobalPosition, Groups.Usables.Members(GetTree()));
        _usePrompt.PointAt(chosen, Hands.Prompt(chosen));
        // The host is told which thing was prompted, so that E acts on that one and no other.
        if (chosen is Node thing && Input.IsActionJustPressed(UseAction))
        {
            RpcId(MultiplayerPeer.TargetPeerServer, MethodName.Use, thing.GetPath());
        }
    }

    private void ShowHands() => _upperBody.Play(Hands.AreFull ? Carrying : Holding);

    private void ShowLegs(float seconds)
    {
        _shownLegsDirection = Smoothing.Angle(_shownLegsDirection, Legs.Direction(Velocity, _shownAim), seconds);
        _legs.GlobalRotation = _shownLegsDirection;
        _legs.Play(Legs.IsWalking(Velocity) ? Walking : Standing);
    }

    // Sent every physics tick, so a lost message is made up for by the next one.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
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
        HealthMessagesReceived++;
        _health.Set(healthFraction);
        _healthHud?.Flash(towards);
    }

    // The host's own E press arrives here too, with the host's id as the sender.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Use(NodePath prompted)
    {
        if (Multiplayer.IsServer()
            && _controls.MayUse(Multiplayer.GetRemoteSenderId())
            && GetNodeOrNull(prompted) is IUsable thing and Node node
            && Groups.Usables.Has(node)
            && Hands.MayUse(GlobalPosition, thing))
        {
            if (Hands.AreFull)
            {
                Hands.LetGo();
            }
            else
            {
                thing.Use(this);
            }
        }
    }

    private float AimAtMouse() => GlobalPosition.AngleToPoint(GetGlobalMousePosition());

    private void ApplyZoom()
    {
        // The window already stretches its content by a fraction, which has to be taken out again.
        var stretch = GetViewport().GetStretchTransform().Scale;
        _camera.Zoom = Vector2.One * CameraZoom.For(GetWindow().Size) / stretch;
    }
}
