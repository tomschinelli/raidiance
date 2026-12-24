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
/// <para>It sends the input to the Host through the messages of the Raider. A message finds its node by the path, and
/// this part is not on the other computers.</para>
/// <para>It has the camera, <see cref="LineOfSight"/>, <see cref="Crosshair"/>, <see cref="UsePrompt"/>,
/// <see cref="HealthHud"/> and <see cref="DownedNotice"/>. <see cref="CameraZoom"/> calculates the zoom.</para>
/// <para>While the player has the <see cref="Menus.RaidMenu"/> open, the Raider does not move or shoot, and does not start to
/// use anything. A Revive that already began goes on while the player holds E.</para>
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
    private RaiderHealth _health = null!;
    private UsePrompt _usePrompt = null!;
    private HealthHud _healthHud = null!;
    private DownedNotice _downedNotice = null!;

    public void Prepare(Raider raider, RaiderHealth health)
    {
        _raider = raider;
        _health = health;
    }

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
        // PROTOTYPE: more than all round, or its soft edges would leave a dim seam behind the Raider.
        _lineOfSight.SetFieldOfView(_raider.FieldOfViewInDegrees * 1.2f);
        // Sounds fade with distance in the Level, which the camera's zoom would change.
        _ears.MakeCurrent();
    }

    /// <summary>The direction from the Raider to the mouse, in radians.</summary>
    // PROTOTYPE: the autopilot aims without the mouse.
    public float AimAtMouse() => !float.IsNaN(_raider.PrototypeAim)
        ? _raider.PrototypeAim
        : _raider.GlobalPosition.AngleToPoint(GetGlobalMousePosition());

    /// <summary>For the Raider to call in each physics tick, before the Host moves it.</summary>
    public void SendInput()
    {
        // Behind the menu, the Raider stands and holds its fire, but still turns to the mouse.
        var listens = !_game.IsMenuOpen;
        var move = listens ? Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown) : Vector2.Zero;
        var triggerHeld = listens && Input.IsActionPressed(FireAction);
        _raider.RpcId(MultiplayerPeer.TargetPeerServer, Raider.MethodName.Steer, move, AimAtMouse(), triggerHeld);
    }

    /// <summary>For the Raider to call in each frame, once it has moved its figure.</summary>
    public void ShowFrame(float seconds)
    {
        if (!Multiplayer.IsServer())
        {
            // The host's rules, run between its messages.
            _health.Tick(seconds);
        }

        ApplyZoom();
        _lineOfSight.LookFrom(_raider.ShownPosition, _raider.ShownAim);
        OfferUse();
        _downedNotice.ReviveProgress = ProgressOfWhoeverRevivesIt();
    }

    public void ShowDowned(bool isDowned)
    {
        _lineOfSight.WashOut(isDowned);
        _downedNotice.Visible = isDowned;
    }

    /// <summary>A Strike came from this direction, seen from the Raider.</summary>
    public void ShowStrike(Vector2 towards) => _healthHud.Flash(towards);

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

    private void OfferUse()
    {
        if (_raider.IsDowned)
        {
            _usePrompt.PointAt(null, null);
            SendUseKey(null, null);
        }
        else if (_raider.RevivesPlayerId != 0)
        {
            // Another Downed Raider may be nearer, but the ring belongs to this one.
            var revived = _raider.GetParent().GetNodeOrNull<Raider>(Raider.NameFor(_raider.RevivesPlayerId));
            _usePrompt.PointAt(revived, Usage.Revive, _raider.ReviveProgress);
            // The host may already have cancelled this, so it has to hear of a new press.
            SendUseKey(revived, Usage.Revive);
        }
        else if (_game.IsMenuOpen)
        {
            _usePrompt.PointAt(null, null);
            SendUseKey(null, null);
        }
        else
        {
            var hands = _raider.Hands;
            var chosen = hands.Choose(_raider.GlobalPosition, IUsable.All.Members(GetTree()));
            _usePrompt.PointAt(chosen, hands.Prompt(chosen));
            SendUseKey(chosen, hands.WhatEDoesTo(chosen));
        }
    }

    /// <summary>
    /// Tells the host that the player pressed E or let go of it, in the order in which they did. Both can happen within
    /// one frame, and then whether E is held now tells which came last.
    /// </summary>
    private void SendUseKey(IUsable? chosen, Usage? usage)
    {
        var isReleased = Input.IsActionJustReleased(UseAction);
        var isHeld = Input.IsActionPressed(UseAction);
        if (isReleased && isHeld)
        {
            _raider.RpcId(MultiplayerPeer.TargetPeerServer, Raider.MethodName.ReleaseUse);
        }

        // The host is told which thing was chosen and what for, so that E does that and nothing else.
        if (Input.IsActionJustPressed(UseAction) && chosen is Node thing && usage is { } wanted)
        {
            _raider.RpcId(MultiplayerPeer.TargetPeerServer, Raider.MethodName.Use, thing.GetPath(), (int)wanted);
        }

        if (isReleased && !isHeld)
        {
            _raider.RpcId(MultiplayerPeer.TargetPeerServer, Raider.MethodName.ReleaseUse);
        }
    }

    private void ApplyZoom()
    {
        // The window already stretches its content by a fraction, which has to be taken out again.
        var stretch = GetViewport().GetStretchTransform().Scale;
        _camera.Zoom = Vector2.One * CameraZoom.For(GetWindow().Size) / stretch;
    }
}
