using Godot;

namespace Raidiance.Weapons;

/// <summary>
/// The crescent of Light that the blade of a <see cref="Sword"/> leaves in the air. It reaches from where the
/// <see cref="Swing"/> began to where the blade is, and then fades.
/// </summary>
/// <remarks>
/// <para>It is only a picture. It makes nobody visible and does not hurt anyone.</para>
/// <para>In the scene, <c>top_level</c> is on. Thus, it does not move with the Raider when the Swing is over. Its shader
/// draws it.</para>
/// </remarks>
public partial class Crescent : Node2D
{
    private static readonly StringName SweptParameter = "swept";
    private static readonly StringName FreshnessParameter = "freshness";

    private float _reach;
    private float _fadeSeconds;
    private bool _isFading;
    // From 1, while the blade still moves, to 0, when nothing is left.
    private float _freshness;

    // Each Sword has its own, because the scene makes it local.
    private ShaderMaterial Look => (ShaderMaterial)Material;

    /// <summary>To be called once, before the first Swing.</summary>
    /// <param name="reach">In pixels, from the middle of the Raider.</param>
    /// <param name="width">How far a whole Swing goes, in radians.</param>
    /// <param name="fadeSeconds">How long it hangs in the air after the Swing.</param>
    public void Prepare(float reach, float width, float fadeSeconds)
    {
        _reach = reach;
        _fadeSeconds = fadeSeconds;
        Look.SetShaderParameter("reach", reach);
        Look.SetShaderParameter("width", width);
        Hide();
    }

    public override void _Process(double delta)
    {
        if (!_isFading)
        {
            return;
        }

        ShowFreshness(_freshness - (float)delta / _fadeSeconds);
        if (_freshness <= 0)
        {
            _isFading = false;
            Hide();
        }
    }

    // The shader leaves out what is not part of the crescent.
    public override void _Draw() => DrawRect(new Rect2(-_reach, -_reach, 2 * _reach, 2 * _reach), Colors.White);

    /// <summary>For each frame of a Swing: brings it to where the blade is.</summary>
    /// <param name="middle">The point that the blade goes around, in the Level.</param>
    /// <param name="bladeDirection">In radians, in the Level.</param>
    /// <param name="swept">How far the blade has come, in radians. Less than zero if it goes to the left.</param>
    public void FollowBlade(Vector2 middle, float bladeDirection, float swept)
    {
        _isFading = false;
        GlobalPosition = middle;
        // Where the Swing began, so that its pixels keep still while it grows.
        GlobalRotation = bladeDirection - swept;
        Look.SetShaderParameter(SweptParameter, swept);
        ShowFreshness(1);
        Show();
    }

    /// <summary>The Swing is over. The crescent stays on the spot.</summary>
    public void FadeOut() => _isFading = true;

    private void ShowFreshness(float freshness)
    {
        _freshness = freshness;
        Look.SetShaderParameter(FreshnessParameter, freshness);
    }
}
