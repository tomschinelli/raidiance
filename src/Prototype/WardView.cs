using System.Linq;
using Godot;
using Raidiance.Enemies;
using Raidiance.Shared;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. What every player hears and sees at an Enemy while Banelight is on it: a hum that rises while a Pattern
/// fills, a dull beat while a shape does not fit, a chime when a Pattern is filled, and the glow if the Host chose it.
/// </summary>
/// <remarks>
/// The cells of the grid are not here. <see cref="AimedEnemyHud"/> draws them. <see cref="WardOpeningView"/> has the sounds
/// of the Ward itself.
/// </remarks>
public partial class WardView : Node2D
{
    // How much higher the hum is just before a Pattern is filled.
    private const float PitchRise = 0.7f;
    private const float GlowReachInTiles = 1.6f;
    private const float GlowEnergy = 1.6f;
    private const float GlowPulsesPerSecond = 2.5f;

    private readonly PrototypeSound _fills = new("Fills", "gen_pattern_fills", -5);
    private readonly PrototypeSound _doesNotFit = new("DoesNotFit", "gen_shape_does_not_fit", -4);
    private readonly PrototypeSound _filled = new("Filled", "gen_pattern_filled", -3);
    private readonly PointLight2D _glow = new() { Name = "Glow", Enabled = false };

    private int? _filledPatterns;
    private float _clock;

    public override void _Ready()
    {
        _glow.Texture = GD.Load<Texture2D>("res://scenes/light_falloff.tres");
        _glow.TextureScale = 2 * Tiles.ToPixels(GlowReachInTiles) / _glow.Texture.GetWidth();
        foreach (var child in new Node[] { _fills, _doesNotFit, _filled, _glow })
        {
            AddChild(child);
        }
    }

    /// <summary>For each frame.</summary>
    /// <param name="isDead">Then only the last chime still sounds.</param>
    public void Show(Ward ward, bool isDead, PrototypeOptions options, float seconds)
    {
        _clock += seconds;
        ChimeIfOneMoreIsFilled(ward);
        var isFilling = !isDead && ward.Effect.HasFlag(LampEffect.Fills);
        var pattern = ward.Patterns.Where(pattern => !pattern.IsFilled).MaxBy(pattern => pattern.FilledShare);
        _fills.PitchScale = 1 + PitchRise * (pattern?.FilledShare ?? 1);
        _fills.PlayWhile(isFilling, seconds);
        _doesNotFit.PlayWhile(!isDead && ward.Effect.HasFlag(LampEffect.DoesNotFit), seconds);
        _glow.Enabled = isFilling && options.HiddenFill is HowHiddenFillShows.EnemyGlows;
        _glow.Energy = GlowEnergy * (0.75f + 0.25f * Mathf.Sin(_clock * Mathf.Tau * GlowPulsesPerSecond));
        _glow.Color = pattern is null ? Colors.White : options.ColourOf(pattern.Kind).Lightened(0.2f);
    }

    // --- Helpers ---

    // Not for what was filled before this computer knew the Enemy.
    private void ChimeIfOneMoreIsFilled(Ward ward)
    {
        var now = ward.Patterns.Count(pattern => pattern.IsFilled);
        if (now > (_filledPatterns ?? now))
        {
            _filled.PlayOnce();
        }

        _filledPatterns = now;
    }
}
