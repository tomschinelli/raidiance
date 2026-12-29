using System;
using Godot;
using Raidiance.Raiders;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. Reads what the player at this computer wants to do with their Lantern and their <see cref="Banelamp"/>,
/// and makes the beam shake.
/// </summary>
/// <remarks>
/// The shaking goes to the Host with the rest. So everyone sees the beam shake in the same way.
/// </remarks>
public sealed class LampInput(Raider raider, PrototypeOptions options, OptionsPanel panel)
{
    // How much of the shaking is a jitter on top of the slow sway.
    private const float JitterShare = 0.3f;

    private static readonly StringName LanternAction = "lantern";
    private static readonly StringName FocusAction = "focus";
    private static readonly StringName AttackAction = "attack";
    private static readonly StringName NextModeAction = "next_mode";
    private static readonly StringName[] ModeActions = ["mode_1", "mode_2", "mode_3", "mode_4", "mode_5"];

    private BanelampKind? _banelamp;
    private bool _isClickOnPanel;
    private float _clock;

    /// <summary>What the player wants right now.</summary>
    public LampWish Wish { get; private set; } = LampWish.AtStart;

    private bool MaySwitchLantern => !raider.IsDowned && raider.RevivesPlayerId == 0;

    /// <summary>For each frame.</summary>
    /// <param name="listens">Not while the player has the menu open.</param>
    /// <param name="crosshairDistance">From the Raider, in pixels.</param>
    public void HandleKeys(bool listens, float crosshairDistance)
    {
        StartWithFirstModeIfOther(Banelamp.HeldBy(raider)?.Kind);
        if (listens)
        {
            HandleModeKeys();
        }

        var isSwitched = listens && MaySwitchLantern && Input.IsActionJustPressed(LanternAction);
        Wish = Wish with
        {
            LanternIsOn = Wish.LanternIsOn != isSwitched,
            WantsFocus = listens && Input.IsActionPressed(FocusAction),
            WantsBanelight = HoldsAttack() && listens,
            CrosshairDistance = crosshairDistance,
        };
    }

    /// <summary>For each physics tick: moves the beam a little.</summary>
    public void Shake(float seconds)
    {
        _clock += seconds;
        var shining = Wish.WhatShines(raider.CanAttack, _banelamp is not null);
        var amount = PrototypeOptions.BeamOf(shining, _banelamp) is { } beam ? options.Get(beam, BeamNumber.Shake) : 0;
        // Two waves, so that it does not swing like a pendulum.
        var sway = 0.6f * Mathf.Sin(_clock * 3.1f) + 0.4f * Mathf.Sin(_clock * 7.3f + 1.3f);
        var jitter = JitterShare * (Random.Shared.NextSingle() * 2 - 1);
        Wish = Wish with { Shake = Mathf.DegToRad(amount * (sway + jitter)) };
    }

    // --- Helpers ---

    private void StartWithFirstModeIfOther(BanelampKind? banelamp)
    {
        if (banelamp != _banelamp)
        {
            _banelamp = banelamp;
            Wish = Wish with { Mode = 0 };
        }
    }

    private void HandleModeKeys()
    {
        if (_banelamp is not { } kind)
        {
            return;
        }

        var modes = BanelampShapes.ModesOf(kind);
        if (Input.IsActionJustPressed(NextModeAction))
        {
            Wish = Wish with { Mode = (Wish.Mode + 1) % modes };
        }

        for (var mode = 0; mode < modes; mode++)
        {
            if (Input.IsActionJustPressed(ModeActions[mode]))
            {
                Wish = Wish with { Mode = mode };
            }
        }
    }

    /// <summary>A click that began on the panel does not count, however far the mouse goes. The space bar always does.</summary>
    private bool HoldsAttack()
    {
        if (Input.IsActionJustPressed(AttackAction))
        {
            _isClickOnPanel = panel.IsUnderMouse;
        }

        return Input.IsActionPressed(AttackAction) && (!_isClickOnPanel || Input.IsPhysicalKeyPressed(Key.Space));
    }
}
