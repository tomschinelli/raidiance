using Godot;
using Raidiance.Enemies;
using Raidiance.Prototype;
using Raidiance.Shared;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// Steers the <see cref="Raider"/> of the player at this computer. It reads what the player presses, shows what only
/// this player sees, and hears the sounds from where the Raider is.
/// </summary>
/// <remarks>
/// <para>Each computer has one, for the Raider of its own player. The Raider of each other player has a
/// <see cref="RaiderRemoteController"/> instead. <see cref="RaiderSpawner"/> makes the choice.</para>
/// <para><see cref="RaiderNetworkGateway"/> sends what the player wants to the Host, and brings the news that only this
/// player gets, such as a Strike.</para>
/// <para>It has the camera, <see cref="LineOfSight"/>, <see cref="Crosshair"/>, <see cref="UsePrompt"/>,
/// <see cref="HealthHud"/> and <see cref="DownedNotice"/>. <see cref="CameraZoom"/> calculates the zoom,
/// <see cref="Aiming"/> decides if the mouse or the stick aims, and <see cref="DeviceUsedLast"/> decides which button the
/// prompt shows, and if a Strike makes a joypad vibrate.</para>
/// <para>While the player has the <see cref="Menus.RaidMenu"/> open, the Raider does not move, does not attack, and does
/// not start to use anything. A Revive that already began goes on while the player holds the use key.</para>
/// </remarks>
public partial class RaiderPlayerController : Node2D
{
    // Kept, because a new one for every question in every tick is a lot of work for the garbage collector.
    private static readonly StringName MoveLeft = "move_left";
    private static readonly StringName MoveRight = "move_right";
    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName MoveDown = "move_down";
    private static readonly StringName AimLeft = "aim_left";
    private static readonly StringName AimRight = "aim_right";
    private static readonly StringName AimUp = "aim_up";
    private static readonly StringName AimDown = "aim_down";
    private static readonly StringName UseAction = "use";
    private static readonly StringName AttackAction = "attack";

    [Export] private Camera2D _camera = null!;
    [Export] private AudioListener2D _ears = null!;
    [Export] private LineOfSight _lineOfSight = null!;

    /// <summary>How far in front of the Raider the crosshair stays while the stick aims.</summary>
    [ExportGroup("Joypad")]
    [Export] public float CrosshairDistanceInTiles { get; private set; } = 4;
    /// <summary>How strongly the joypad vibrates when a Strike hits, from 0 to 1.</summary>
    [Export] public float StrikeVibrationStrength { get; private set; } = 1;
    [Export] public float StrikeVibrationSeconds { get; private set; } = 0.25f;

    private Game _game = null!;
    private Raider _raider = null!;
    private RaiderNetworkGateway _network = null!;
    // The dead zone stands in the Input Map of the project, next to the one for walking.
    private readonly Aiming _aiming = new(InputMap.ActionGetDeadzone(AimLeft));
    private readonly DeviceUsedLast _deviceUsedLast =
        new(InputMap.ActionGetDeadzone(MoveLeft), InputMap.ActionGetDeadzone(AimLeft));
    private Crosshair _crosshair = null!;
    private UsePrompt _usePrompt = null!;
    private HealthHud _healthHud = null!;
    private DownedNotice _downedNotice = null!;
    // PROTOTYPE
    private LampInput _lampInput = null!;
    private ShapeHud _shapeHud = null!;
    private AimedEnemyHud _aimedEnemyHud = null!;
    private readonly FocusVibration _focusVibration = new();

    // What the use key acts on now, and what it does to it.
    private IUsable? _thingToUse;
    private Usage? _usage;

    /// <summary>
    /// Which way its player aims, in radians. The Host gets this direction, and this computer draws the Raider with it.
    /// </summary>
    private float Aim =>
        _aiming.StickDirection?.Angle() ?? _raider.GlobalPosition.AngleToPoint(GetGlobalMousePosition());

    /// <summary>PROTOTYPE. From the Raider, in pixels.</summary>
    private float CrosshairDistance => _aiming.StickDirection is null
        ? _raider.GlobalPosition.DistanceTo(GetGlobalMousePosition())
        : Tiles.ToPixels(CrosshairDistanceInTiles);

    private bool IsReviving => _raider.RevivesPlayerId != 0;

    private bool MayAttack => !_game.IsMenuOpen && _raider.CanAttack;

    public override void _Ready()
    {
        _game = Game.Of(this);
        _crosshair = new Crosshair { Name = nameof(Crosshair) };
        AddChild(_crosshair);
        _usePrompt = new UsePrompt { Name = nameof(UsePrompt) };
        AddChild(_usePrompt);
        _healthHud = new HealthHud(_raider.ShownHealth) { Name = nameof(HealthHud) };
        AddChild(_healthHud);
        _downedNotice = new DownedNotice { Name = nameof(DownedNotice) };
        AddChild(_downedNotice);
        _lampInput = new LampInput(_raider, _game.Options, _game.OptionsPanel);
        _shapeHud = new ShapeHud { Name = nameof(ShapeHud) };
        AddChild(_shapeHud);
        _aimedEnemyHud = new AimedEnemyHud { Name = nameof(AimedEnemyHud) };
        AddChild(_aimedEnemyHud);
        // Sounds fade with distance in the Level, which the camera's zoom would change.
        _ears.MakeCurrent();
        _network.StrikeArrived += ShowStrike;
        _network.ReviveArrived += ShowRevive;
        _raider.DownedChanged += ShowDownedOrStanding;
        // The Raider is ready after its children, and has no Weapon before that.
        _raider.Ready += ListenToWeaponIfAny;
        _raider.StayVisibleInDarkness();
        ShowDownedOrStanding();
        Input.JoyConnectionChanged += ForgetJoypadIfUnplugged;
    }

    public override void _PhysicsProcess(double delta)
    {
        HandleInputKeys();
        // PROTOTYPE
        _lampInput.Shake((float)delta);
        _network.AskHostToUseLamps(_lampInput.Wish);
    }

    public override void _Process(double delta)
    {
        HandleAimInput();
        _raider.ShowAimingAtOnce(Aim, (float)delta);
        // PROTOTYPE
        _lampInput.HandleKeys(listens: !_game.IsMenuOpen, CrosshairDistance);
        _raider.ShowLampsAtOnce(_lampInput.Wish);
        _focusVibration.ContinueWhile(_raider.Lamps.Focus.IsOn, _deviceUsedLast.Joypad, (float)delta);
        ChooseThingToUse();
        ShowDisplays();
        HandleUseKeyInput();
        HandleAttackKeyInput();
    }

    public override void _ExitTree() => Input.JoyConnectionChanged -= ForgetJoypadIfUnplugged;

    // Sees every event before the menu can take it. An action without a device is none of these.
    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventJoypadButton { Pressed: true }:
                _deviceUsedLast.UseJoypad(@event.Device);
                break;
            case InputEventJoypadMotion motion:
                _deviceUsedLast.UseJoypadIfTilted(motion.Device, motion.Axis, motion.AxisValue);
                break;
            case InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true }:
                _deviceUsedLast.UseMouseAndKeyboard();
                break;
            case InputEventMouseMotion motion:
                _deviceUsedLast.UseMouseAndKeyboardIfMouseMoved(motion.Relative);
                break;
        }
    }

    /// <summary>To be called before it enters the tree.</summary>
    public void Prepare(Raider raider)
    {
        _raider = raider;
        _network = raider.Network;
    }

    // --- Helpers ---

    private void ListenToWeaponIfAny()
    {
        if (_raider.Weapon is { } weapon)
        {
            weapon.AttackStarted += ShowAttackToAll;
            weapon.EnemyTouched += ShowContactToAll;
        }
    }

    // This player sees both at once, and does not wait for the Host.
    private void ShowAttackToAll(int variant)
    {
        _raider.ShowAttack(variant);
        _network.AskHostToPassOnAttack(variant);
    }

    private void ShowContactToAll(IAttackable enemy)
    {
        _raider.ShowContact(enemy);
        _network.AskHostToPassOnContact(enemy);
    }

    private void ShowDownedOrStanding()
    {
        _lineOfSight.WashOut(_raider.IsDowned);
        _downedNotice.Visible = _raider.IsDowned;
    }

    /// <summary>For moving, and for telling the Host the aim.</summary>
    private void HandleInputKeys()
    {
        // Behind the menu, the Raider stands, but still turns to where the player aims.
        var listens = !_game.IsMenuOpen;
        var move = listens ? Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown) : Vector2.Zero;
        _network.AskHostToSteer(move, Aim);
    }

    /// <summary>For the mouse and the right stick, before anything asks for <see cref="Aim"/>.</summary>
    private void HandleAimInput()
    {
        _aiming.FollowMouseIfMoved(GetViewport().GetMousePosition());
        // Without a dead zone here, because the rule has its own.
        _aiming.FollowStickIfTilted(Input.GetVector(AimLeft, AimRight, AimUp, AimDown, deadzone: 0));
    }

    private void ChooseThingToUse()
    {
        (_thingToUse, _usage) = (null, null);
        if (_raider.IsDowned)
        {
            return;
        }

        if (IsReviving)
        {
            // Another Downed Raider may be nearer, but the ring belongs to this one. The host may already have cancelled
            // this, so it has to hear of a new press.
            _thingToUse = _raider.GetParent().GetNodeOrNull<Raider>(Raider.NameFor(_raider.RevivesPlayerId));
            _usage = Usage.Revive;
        }
        else if (!_game.IsMenuOpen)
        {
            _thingToUse = _raider.Hands.WhatUseKeyActsOn(_raider.GlobalPosition, IUsable.All.Members(GetTree()));
            _usage = _raider.Hands.WhatUseKeyDoesTo(_thingToUse);
        }
    }

    /// <summary>All that this player sees around the Raider, once the figure is in its place.</summary>
    private void ShowDisplays()
    {
        ApplyZoom();
        ShowCrosshair();
        _lineOfSight.LookFrom(_raider.ShownPosition);
        ShowUsePrompt();
        ShowGridsOfSeenEnemies();
        ShowOwnShapeAndAimedEnemy();
        _downedNotice.ReviveProgress = ProgressOfWhoeverRevivesIt();
    }

    /// <summary>PROTOTYPE.</summary>
    private void ShowOwnShapeAndAimedEnemy()
    {
        var kind = Banelamp.HeldBy(_raider)?.Kind;
        _shapeHud.ShowShape(
            kind, _lampInput.Wish.Mode, kind is { } held ? _game.Options.ColourOf(held) : default, _game.Options.GridSize);
        (BanelampKind, int)? ownShape = kind is { } own ? (own, _lampInput.Wish.Mode) : null;
        _aimedEnemyHud.ShowFor(_raider, Aim, CrosshairDistance, ownShape, _game.LevelOverseer, (float)GetProcessDeltaTime());
    }

    /// <summary>For pressing the use key and letting go of it.</summary>
    private void HandleUseKeyInput()
    {
        // Both can happen within one frame, and then whether the use key is held now tells which came last.
        var isReleased = Input.IsActionJustReleased(UseAction);
        var isHeld = Input.IsActionPressed(UseAction);
        if (isReleased && isHeld)
        {
            _network.AskHostToStopReviving();
        }

        if (Input.IsActionJustPressed(UseAction) && _thingToUse is Node thing && _usage is { } usage)
        {
            _network.AskHostToUse(thing, usage);
        }

        if (isReleased && !isHeld)
        {
            _network.AskHostToStopReviving();
        }
    }

    /// <summary>For the attack key, which counts when it goes down.</summary>
    private void HandleAttackKeyInput()
    {
        if (!MayAttack)
        {
            _raider.Weapon?.ForgetWaitingAttack();
        }
        else if (Input.IsActionJustPressed(AttackAction))
        {
            _raider.Weapon?.AttackWhenReady();
        }
    }

    /// <summary>A Strike came from this direction, seen from the Raider.</summary>
    private void ShowStrike(float healthFraction, Vector2 towards)
    {
        _raider.ShownHealth.Set(healthFraction);
        _healthHud.Flash(towards);
        VibrateIfJoypad(StrikeVibrationStrength, StrikeVibrationSeconds);
        // PROTOTYPE
        _focusVibration.MakeWayFor(StrikeVibrationSeconds);
    }

    private void ShowRevive(float healthFraction) => _raider.ShownHealth.Set(healthFraction);

    private void ForgetJoypadIfUnplugged(long device, bool isConnected)
    {
        if (!isConnected)
        {
            _aiming.ForgetStick();
            _deviceUsedLast.ForgetJoypadIfUsedLast((int)device);
        }
    }

    private void VibrateIfJoypad(float strength, float seconds)
    {
        if (_deviceUsedLast.Joypad is { } device)
        {
            // Both motors of the joypad, so that it is as strong as it can be.
            Input.StartJoyVibration(device, weakMagnitude: strength, strongMagnitude: strength, duration: seconds);
        }
    }

    private void ApplyZoom()
    {
        // The window already stretches its content by a fraction, which has to be taken out again.
        var stretch = GetViewport().GetStretchTransform().Scale;
        _camera.Zoom = Vector2.One * CameraZoom.For(GetWindow().Size) / stretch;
    }

    private void ShowCrosshair()
    {
        var distance = Tiles.ToPixels(CrosshairDistanceInTiles);
        Vector2? spotIfStickAims = _raider.ShownPosition + _aiming.StickDirection * distance;
        _crosshair.PointAt(spotIfStickAims);
    }

    private void ShowUsePrompt()
    {
        _usePrompt.ShowButtonOf(isJoypad: _deviceUsedLast.Joypad is not null);
        if (IsReviving && !_raider.IsDowned)
        {
            // Also when the player of the Downed Raider just left, until the Host ends the Revive.
            _usePrompt.PointAt(_thingToUse, _usage, _raider.ReviveProgress);
        }
        else if (_thingToUse is null)
        {
            _usePrompt.PointAt(null, null);
        }
        else
        {
            _usePrompt.PointAt(_thingToUse, _raider.Hands.Prompt(_thingToUse));
        }
    }

    private void ShowGridsOfSeenEnemies()
    {
        foreach (var display in EnemyGridDisplay.All.Members(GetTree()))
        {
            display.ShowFor(_raider, _game.LevelOverseer);
        }
    }

    /// <summary>With several of them, whoever is done first counts.</summary>
    private float? ProgressOfWhoeverRevivesIt()
    {
        float? most = null;
        if (_raider.IsDowned)
        {
            foreach (var other in Raider.All.Members(GetTree()))
            {
                if (other.RevivesPlayerId == _raider.PlayerId)
                {
                    most = Mathf.Max(most ?? 0, other.ReviveProgress);
                }
            }
        }

        return most;
    }
}
