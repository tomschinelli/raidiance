using Godot;
using Raidiance.Sight;

namespace Raidiance.Raiders;

/// <summary>
/// The part of a <see cref="Raider"/> that is only for the player at this computer. It reads what the player presses,
/// shows what only this player sees, and hears the sounds from where the Raider is.
/// </summary>
/// <remarks>
/// <para>Each computer makes one, for the Raider of its own player. The Raiders of the other players do not have this
/// part.</para>
/// <para>The Raider sends the messages to the Host, because this part is not on the other computers.</para>
/// <para>It has the camera, <see cref="LineOfSight"/>, <see cref="Crosshair"/>, <see cref="UsePrompt"/>,
/// <see cref="HealthHud"/> and <see cref="DownedNotice"/>. <see cref="CameraZoom"/> calculates the zoom.</para>
/// <para>While the player has the <see cref="Menus.RaidMenu"/> open, the Raider does not move or shoot, and does not start to
/// use anything. A Revive that already began goes on while the player holds the use key.</para>
/// </remarks>
public partial class OwnPlayer : Node2D
{
    // Kept, because a new one for every question in every tick is a lot of work for the garbage collector.
    private static readonly StringName MoveLeft = "move_left";
    private static readonly StringName MoveRight = "move_right";
    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName MoveDown = "move_down";
    private static readonly StringName FireAction = "fire";
    private static readonly StringName UseAction = "use";

    [Export] private Camera2D _camera = null!;
    [Export] private AudioListener2D _ears = null!;
    [Export] private LineOfSight _lineOfSight = null!;

    private Game _game = null!;
    private Raider _raider = null!;
    // The host has the correct one. This one runs by the same rules between the messages of the host.
    private readonly RaiderHealth _health = new();
    private UsePrompt _usePrompt = null!;
    private HealthHud _healthHud = null!;
    private DownedNotice _downedNotice = null!;

    // What the use key acts on now, and what it does to it.
    private IUsable? _thingToUse;
    private Usage? _usage;

    public float HealthFraction => _health.Fraction;

    private bool IsReviving => _raider.RevivesPlayerId != 0;

    public override void _Ready()
    {
        _game = Game.Of(this);
        AddChild(new Crosshair { Name = nameof(Crosshair) });
        _usePrompt = new UsePrompt { Name = nameof(UsePrompt) };
        AddChild(_usePrompt);
        _healthHud = new HealthHud(_health) { Name = nameof(HealthHud) };
        AddChild(_healthHud);
        _downedNotice = new DownedNotice { Name = nameof(DownedNotice) };
        AddChild(_downedNotice);
        _lineOfSight.SetFieldOfView(_raider.FieldOfViewInDegrees);
        // Sounds fade with distance in the Level, which the camera's zoom would change.
        _ears.MakeCurrent();
    }

    /// <summary>To be called before it enters the tree.</summary>
    public void Prepare(Raider raider) => _raider = raider;

    /// <summary>The direction from the Raider to the mouse, in radians.</summary>
    public float AimAtMouse() => _raider.GlobalPosition.AngleToPoint(GetGlobalMousePosition());

    /// <summary>
    /// For moving, aiming and attacking. The Raider calls it in each physics tick, before the Host moves it.
    /// </summary>
    public void HandleInputKeys()
    {
        // Behind the menu, the Raider stands and holds its fire, but still turns to the mouse.
        var listens = !_game.IsMenuOpen;
        var move = listens ? Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown) : Vector2.Zero;
        var triggerHeld = listens && Input.IsActionPressed(FireAction);
        _raider.AskHostToSteer(move, AimAtMouse(), triggerHeld);
    }

    /// <summary>
    /// For pressing the use key and letting go of it. The Raider calls it in each frame, right after
    /// <see cref="ShowFrame"/> has chosen the thing for the prompt, because the key acts on what the prompt shows.
    /// </summary>
    public void HandleUseKeyInput()
    {
        // Both can happen within one frame, and then whether the use key is held now tells which came last.
        var isReleased = Input.IsActionJustReleased(UseAction);
        var isHeld = Input.IsActionPressed(UseAction);
        if (isReleased && isHeld)
        {
            _raider.AskHostToStopReviving();
        }

        if (Input.IsActionJustPressed(UseAction) && _thingToUse is Node thing && _usage is { } usage)
        {
            _raider.AskHostToUse(thing, usage);
        }

        if (isReleased && !isHeld)
        {
            _raider.AskHostToStopReviving();
        }
    }

    /// <summary>For the Raider to call in each frame, once it has moved its figure.</summary>
    public void ShowFrame(float seconds)
    {
        _health.Tick(seconds);
        ApplyZoom();
        _lineOfSight.LookFrom(_raider.ShownPosition, _raider.ShownAim);
        ChooseThingToUse();
        ShowUsePrompt();
        _downedNotice.ReviveProgress = ProgressOfWhoeverRevivesIt();
    }

    public void ShowDowned(bool isDowned)
    {
        _lineOfSight.WashOut(isDowned);
        _downedNotice.Visible = isDowned;
    }

    /// <summary>A Strike came from this direction, seen from the Raider.</summary>
    public void ShowStrike(float healthFraction, Vector2 towards)
    {
        _health.Set(healthFraction);
        _healthHud.Flash(towards);
    }

    public void ShowRevive(float healthFraction) => _health.Set(healthFraction);

    // --- Helpers ---

    private void ApplyZoom()
    {
        // The window already stretches its content by a fraction, which has to be taken out again.
        var stretch = GetViewport().GetStretchTransform().Scale;
        _camera.Zoom = Vector2.One * CameraZoom.For(GetWindow().Size) / stretch;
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

    private void ShowUsePrompt()
    {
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
