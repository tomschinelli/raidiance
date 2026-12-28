using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// The Weapon that each Raider has at the start of a Raid. At rest it is a dark hilt without a blade, and it makes no
/// Light. One click makes one <see cref="Swing"/>.
/// </summary>
/// <remarks>
/// <para><see cref="NextSwing"/> decides when a Swing starts and from which side. The Swing itself knows where the blade
/// is, and which Enemy stops it.</para>
/// <para>At this time, a Swing does nothing to the Enemy that stops it. It exposes its Raider with a
/// <see cref="WeaponLight"/>, and Enemies can Sense it.</para>
/// <para>What one sees of a Swing is the <see cref="Blade"/> and its <see cref="Crescent"/>.</para>
/// </remarks>
public partial class Sword : Weapon, ISwingNumbers
{
    // In pixels from the middle of the Raider. They must fit the hands in the pictures of the Raider.
    private const float HandDistance = 19;
    private const float BladeStartDistance = 29;

    private static readonly StringName SwingAnimation = "sword_swing";

    [Export] private Blade _blade = null!;
    [Export] private Sprite2D _hilt = null!;
    [Export] private Crescent _crescent = null!;
    [Export] private AudioStreamPlayer2D _sound = null!;
    [Export] private WeaponLight _light = null!;

    [ExportGroup("Swing")]
    [Export] public float SecondsBetweenSwings { get; private set; } = 0.5f;
    /// <summary>A click this much too early still makes a Swing, as soon as one can start.</summary>
    [Export] public float EarlyClickSeconds { get; private set; } = 0.2f;
    /// <summary>How long the blade needs for its way from one side to the other.</summary>
    [Export] public float SwingSeconds { get; private set; } = 0.2f;
    /// <summary>From the middle of the Raider.</summary>
    [Export] public float ReachInTiles { get; private set; } = 2;
    [Export] public float WidthInDegrees { get; private set; } = 130;
    [Export] public float StopSeconds { get; private set; } = 0.1f;
    [Export] public float PullOutSeconds { get; private set; } = 0.1f;

    [ExportGroup("Light")]
    [Export] public float LightReachInTiles { get; private set; } = 2.5f;
    /// <summary>How long the Light stays on after the end of the Swing. A blade that went through shines as long.</summary>
    [Export] public float LightSecondsAfterSwing { get; private set; } = 0.3f;
    /// <summary>How long the crescent hangs in the air, while it fades.</summary>
    [Export] public float CrescentFadeSeconds { get; private set; } = 0.34f;

    [ExportGroup("Noise")]
    [Export] public float NoiseLoudnessInTiles { get; private set; } = 12;

    private NextSwing _nextSwing = null!;
    // Only while one is under way.
    private Swing? _swing;
    private SwingSide _shownSide;
    // Where the Sword is between two Swings. The next one starts there.
    private SwingSide _restingSide = SwingSide.Right;
    // Never false again: only the player at this computer clicks, so the Swings of one Sword are all theirs or none.
    // The others wait for the message about the contact, and judge nothing.
    private bool _isOwnSwing;

    /// <summary>
    /// Public for the checks: the side of the Swing that this computer shows now, or an empty text if it shows none.
    /// </summary>
    public string ShownSide => _swing?.Side.ToString() ?? "";

    /// <summary>Public for the checks: the name of the Enemy that stops the shown Swing, or an empty text.</summary>
    public string ShownContact => (_swing?.StoppedBy as Node)?.Name ?? "";

    public override StringName? AttackAnimation => _swing is null ? null : SwingAnimation;

    public override bool IsAttackStopped => _swing?.StoppedBy is not null;

    public override bool IsOnTheLeft => (_swing?.Side ?? _restingSide) is SwingSide.Left;

    public override void _Ready()
    {
        _nextSwing = new NextSwing(SecondsBetweenSwings, EarlyClickSeconds);
        _crescent.Prepare(Tiles.ToPixels(ReachInTiles), Mathf.DegToRad(WidthInDegrees), CrescentFadeSeconds);
    }

    // The controller hands on the click earlier in the same frame, so a Swing starts without delay.
    public override void _Process(double delta)
    {
        ContinueSwingIfAny((float)delta);
        if (_nextSwing.StartIfClicked((float)delta) is { } side)
        {
            _isOwnSwing = true;
            ReportAttackStart((int)side);
        }
    }

    public override void AttackWhenReady() => _nextSwing.ClickIfNotTooEarly();

    public override void ForgetWaitingAttack() => _nextSwing.ForgetClick();

    public override void ShowAttack(int variant) => ShowSwing((SwingSide)variant);

    public override void ShowContact(IAttackable enemy)
    {
        // Hidden, so its Raider cannot attack any more, and the message is too late.
        if (!Visible)
        {
            return;
        }

        // The message can come a little late, when the blade already went through here.
        _swing ??= new Swing(_shownSide, this, GlobalRotation);
        // Changes nothing for the attacker, whose own Swing has stopped there already.
        _swing.StopAt(enemy, GlobalPosition);
        ShowStop();
    }

    public override void MakeAttackNoiseOnHost() =>
        MakeNoiseOnHost(new NoiseMade(Holder.Centre, NoiseLoudnessInTiles));

    public override void EndAttackIfAny()
    {
        if (_swing is null)
        {
            return;
        }

        // Nothing is left of a blade that was pulled out of an Enemy.
        _blade.GoOutIn(_swing.StoppedBy is null ? LightSecondsAfterSwing : 0);
        _crescent.FadeOut();
        RestForNextSwing(_swing);
        _swing = null;
    }

    // --- Helpers ---

    /// <summary>Starts all that one sees and hears of a Swing, on every computer.</summary>
    private void ShowSwing(SwingSide side)
    {
        _swing = new Swing(side, this, GlobalRotation);
        _shownSide = side;
        _blade.Shine();
        PlaceBlade();
        _sound.Play();
        ShineUntilAfter(SwingSeconds);
    }

    private void ContinueSwingIfAny(float seconds)
    {
        if (_swing is null)
        {
            return;
        }

        var enemies = _isOwnSwing ? IAttackable.All.Members(GetTree()) : [];
        var surroundings = Game.Of(this).Surroundings;
        if (_swing.ContinueUntilContact(seconds, GlobalPosition, GlobalRotation, enemies, surroundings) is { } enemy)
        {
            _nextSwing.ComeFromSameSide();
            ReportContact(enemy);
        }

        PlaceBlade();
        if (_swing.IsOver)
        {
            EndAttackIfAny();
        }
    }

    /// <summary>Starts all that one sees of the stop of a Swing at an Enemy, on every computer.</summary>
    private void ShowStop()
    {
        _blade.Shine();
        PlaceBlade();
        ShineUntilAfter(StopSeconds + PullOutSeconds);
    }

    private void ShineUntilAfter(float restOfSwingSeconds) =>
        _light.ShineFor(restOfSwingSeconds + LightSecondsAfterSwing, LightReachInTiles, Holder);

    // The blade starts at the hilt, which stays in the hand. Its tip goes around the middle of the Raider.
    private void PlaceBlade()
    {
        // The Sword turns with the Raider, but the blade does not while an Enemy stops it.
        var direction = Vector2.FromAngle(_swing!.BladeDirection - GlobalRotation);
        var tip = direction * Tiles.ToPixels(ReachInTiles);
        _blade.Position = direction * BladeStartDistance;
        _blade.ReachTo(tip.Lerp(_blade.Position, _swing.PulledOut));
        PlaceHilt(direction);

        // It stays where the blade stopped while the blade comes out.
        if (_swing.PulledOut > 0)
        {
            _crescent.FadeOut();
        }
        else
        {
            _crescent.FollowBlade(GlobalPosition, _swing.BladeDirection, _swing.SweptAngle);
        }
    }

    // On the other side, or back where it came from if an Enemy stopped the blade.
    private void RestForNextSwing(Swing swing)
    {
        var otherSide = swing.Side is SwingSide.Right ? SwingSide.Left : SwingSide.Right;
        var startAngle = swing.BladeAngle - swing.SweptAngle;
        _restingSide = swing.StoppedBy is null ? otherSide : swing.Side;
        PlaceHilt(Vector2.FromAngle(swing.StoppedBy is null ? -startAngle : startAngle));
    }

    private void PlaceHilt(Vector2 direction)
    {
        _hilt.Rotation = direction.Angle();
        _hilt.Position = direction * HandDistance;
    }
}
