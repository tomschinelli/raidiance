using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// Light that a Weapon makes for a moment. It only reveals, and counts for the rules only while it shines.
/// It looks the same as a placed Light Source and goes out without fading, so that the picture agrees with
/// the rules.
/// </summary>
public partial class WeaponLight : PointLight2D, ILightSource
{
    private float _secondsLeft;

    [Export] public float ReachInTiles { get; private set; } = 1;

    public float HurtRadiusInTiles => 0;

    public float HurtPerSecondAtCentre => 0;

    public float Facing => 0;

    public float WidthInDegrees => 360;

    public Vector2 Centre => GlobalPosition;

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
        AddToGroup(Groups.LightSources);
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
        RemoveFromGroup(Groups.LightSources);
    }
}
