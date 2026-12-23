using Godot;
using Raidiance.Levels;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// The short Light of a Weapon: the flash of a <see cref="Gun"/> and the Light of a <see cref="Shot"/>. It shows
/// characters, but it does not hurt them.
/// </summary>
/// <remarks>
/// It looks the same as the Light of a <see cref="Levels.LightSource"/>. It stops suddenly and does not fade, so that
/// the picture agrees with the rules.
/// </remarks>
public partial class WeaponLight : PointLight2D, ILightSource
{
    private float _secondsLeft;

    [Export] public float ReachInTiles { get; private set; } = 1;

    public float HurtRadiusInTiles => 0;

    public float HurtPerSecondAtCentre => 0;

    public Vector2 Centre => GlobalPosition;

    public bool IsBrief => true;

    public bool IsShining => _secondsLeft > 0;

    public override void _Ready()
    {
        TextureScale = 2 * Tiles.ToPixels(ReachInTiles) / Texture.GetWidth();
        GoOut();
    }

    /// <summary>Until told otherwise.</summary>
    public void Shine() => ShineFor(float.PositiveInfinity);

    /// <summary>Starts over if it already shines.</summary>
    public void ShineFor(float seconds)
    {
        _secondsLeft = seconds;
        Enabled = true;
        Groups.LightSources.Add(this);
    }

    public override void _Process(double delta)
    {
        if (!IsShining || float.IsPositiveInfinity(_secondsLeft))
        {
            return;
        }

        _secondsLeft -= (float)delta;
        if (!IsShining)
        {
            GoOut();
        }
    }

    private void GoOut()
    {
        _secondsLeft = 0;
        Enabled = false;
        Groups.LightSources.Remove(this);
    }
}
