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
/// is.</para>
/// <para>A Swing touches nothing at this time. It exposes its Raider with a <see cref="WeaponLight"/>, and Enemies can
/// Sense it.</para>
/// </remarks>
public partial class Sword : Weapon
{
    [Export] private Line2D _blade = null!;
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

    [ExportGroup("Light")]
    [Export] public float LightReachInTiles { get; private set; } = 2.5f;
    /// <summary>How long the Light stays on after the blade is at the end of its way.</summary>
    [Export] public float LightSecondsAfterSwing { get; private set; } = 0.3f;

    [ExportGroup("Noise")]
    [Export] public float NoiseLoudnessInTiles { get; private set; } = 12;

    private NextSwing _nextSwing = null!;
    // Only while one is under way.
    private Swing? _swing;

    /// <summary>
    /// Public for the checks: the side of the Swing that this computer shows now, or an empty text if it shows none.
    /// </summary>
    public string ShownSide => _swing?.Side.ToString() ?? "";

    public override void _Ready()
    {
        _nextSwing = new NextSwing(SecondsBetweenSwings, EarlyClickSeconds);
        _blade.Hide();
    }

    // The Raider hands on the click earlier in the same frame, so a Swing starts without delay.
    public override void _Process(double delta)
    {
        ContinueSwingIfAny((float)delta);
        if (_nextSwing.StartIfClicked((float)delta) is { } side)
        {
            ShowSwing(side);
            ReportAttack((int)side);
        }
    }

    public override void Click() => _nextSwing.Click();

    public override void ForgetClick() => _nextSwing.ForgetClick();

    public override void ShowAttack(int variant) => ShowSwing((SwingSide)variant);

    public override void MakeAttackNoiseOnHost() =>
        MakeNoiseOnHost(new NoiseMade(Holder.Centre, NoiseLoudnessInTiles));

    // --- Helpers ---

    /// <summary>Starts all that one sees of a Swing, on every computer.</summary>
    private void ShowSwing(SwingSide side)
    {
        _swing = new Swing(side, SwingSeconds, WidthInDegrees);
        _blade.Show();
        PlaceBlade(_swing.BladeAngle);
        _light.ShineFor(SwingSeconds + LightSecondsAfterSwing, LightReachInTiles, Holder);
    }

    private void ContinueSwingIfAny(float seconds)
    {
        if (_swing is null)
        {
            return;
        }

        _swing.Continue(seconds);
        PlaceBlade(_swing.BladeAngle);
        if (_swing.IsOver)
        {
            EndSwing();
        }
    }

    private void EndSwing()
    {
        _swing = null;
        _blade.Hide();
    }

    // The blade starts at the hilt, which stays in the hand. Its tip goes around the middle of the Raider.
    private void PlaceBlade(float angle) =>
        _blade.SetPointPosition(1, Vector2.FromAngle(angle) * Tiles.ToPixels(ReachInTiles));
}
