using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Enemies;
using Raidiance.Raiders;
using Raidiance.Sight;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. The part of a <see cref="Ward"/> that is only on the computer of the Host. It looks which Lights are on the
/// Enemy, opens and closes the Ward, fills the Patterns, and tells how much the Light slows the Enemy.
/// </summary>
public sealed class WardHost(Stalker stalker, Ward ward)
{
    /// <summary>How long an Enemy stays as slow as in a Focused beam once that has left it.</summary>
    public const float SecondsHeldAfterBeam = 1;

    private const float SpeedShareInLight = 0.5f;

    private readonly Game _game = Game.Of(stalker);
    private float _secondsHeld;

    /// <summary>The Raiders whose Focused beam is on it now.</summary>
    public IReadOnlyList<Raider> FocusedBy { get; private set; } = [];

    /// <summary>The Raiders whose Banelight is on it now, also if their shape does not fit.</summary>
    public IReadOnlyList<Raider> BanelitBy { get; private set; } = [];

    /// <summary>Whether a Focused beam is on it, or was a moment ago. Then it starts no Strike.</summary>
    public bool IsHeld => _secondsHeld > 0;

    /// <summary>How fast it walks, as a share of its usual speed. It does not count for a lunge.</summary>
    public float SpeedShare => this switch
    {
        { IsHeld: true } => _game.Options.SpeedShareInBeam,
        _ when IsInNormalLight() => SpeedShareInLight,
        _ => 1,
    };

    /// <summary>For each physics tick.</summary>
    public void Continue(float seconds)
    {
        if (ward.GridSize != _game.Options.GridSize)
        {
            ward.StartAnew(_game.Options.GridSize);
        }

        var raiders = Raider.All.Members(stalker.GetTree());
        FocusedBy = [.. raiders.Where(raider => raider.Shining is Shining.Focus && Reaches(raider.Lamps.Focus))];
        BanelitBy = [.. raiders.Where(raider => raider.Shining is Shining.Banelamp && Reaches(raider.Lamps.Banelight))];
        OpenOrClose(seconds);
        ward.Effect = FocusedBy.Count > 0 ? LampEffect.InFocus : LampEffect.None;
        foreach (var raider in BanelitBy)
        {
            FillIfFits(raider, seconds);
        }
    }

    // --- Helpers ---

    private void OpenOrClose(float seconds)
    {
        if (FocusedBy.Count > 0)
        {
            _secondsHeld = SecondsHeldAfterBeam;
            ward.Open(seconds / _game.Options.SecondsToOpen);
        }
        else
        {
            _secondsHeld -= seconds;
            ward.Close(seconds / _game.Options.SecondsToClose);
        }
    }

    private void FillIfFits(Raider raider, float seconds)
    {
        if (Banelamp.HeldBy(raider)?.Kind is not { } kind)
        {
            return;
        }

        var pattern = ward.Patterns.FirstOrDefault(pattern => (pattern.Kind, pattern.Mode) == (kind, raider.Mode));
        if (pattern is null)
        {
            ward.Effect |= LampEffect.DoesNotFit;
        }
        // One that is already filled fits, so it sounds like neither.
        else if (!pattern.IsFilled)
        {
            pattern.FilledShare = Mathf.Min(1, pattern.FilledShare + seconds / _game.Options.SecondsToFill);
            ward.Effect |= LampEffect.Fills;
        }
    }

    private bool IsInNormalLight() => ILightSource.AllOn.Members(stalker.GetTree())
        .Any(light => !light.IsBrief && light is not LampLight { IsOnlyGlow: true } && Reaches(light));

    // Only its middle counts, as in all rules on Light.
    private bool Reaches(ILightSource light) =>
        light.Covers(stalker.Centre - light.Centre) && !_game.Surroundings.IsLightBlocked(light.Centre, stalker.Centre);
}
