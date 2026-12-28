using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Weapons;

/// <summary>
/// The short Light of a Weapon. It shows characters, but it does not hurt them.
/// </summary>
/// <remarks>
/// <para>It is violet, so it does not look like the Light of a <see cref="Levels.LightSource"/>. It stops suddenly and
/// does not fade, so that the picture agrees with the rules.</para>
/// <para>It goes out by itself when its time is over, and at once when the Weapon is not visible.</para>
/// </remarks>
public partial class WeaponLight : PointLight2D, ILightSource
{
    private float _secondsLeft;
    // Only known once it has shone.
    private ICharacter _holder = null!;

    public float ReachInTiles { get; private set; }

    public float HurtRadiusInTiles => 0;

    public float HurtPerSecondAtCentre => 0;

    /// <summary>For the rules it is where the Host has the holder, not where a computer draws them.</summary>
    public Vector2 Centre => _holder.Centre;

    public bool IsBrief => true;

    public bool IsShining => _secondsLeft > 0;

    public override void _Ready() => GoOut();

    /// <summary>A hidden Light is not drawn, so it must not count for the rules either.</summary>
    public override void _Notification(int what)
    {
        if (what == CanvasItem.NotificationVisibilityChanged && IsShining && !IsVisibleInTree())
        {
            GoOut();
        }
    }

    /// <summary>Starts over if it already shines.</summary>
    public void ShineFor(float seconds, float reachInTiles, ICharacter holder)
    {
        _holder = holder;
        ReachInTiles = reachInTiles;
        TextureScale = 2 * Tiles.ToPixels(reachInTiles) / Texture.GetWidth();
        _secondsLeft = seconds;
        Enabled = true;
        ILightSource.AllOn.Add(this);
    }

    public override void _Process(double delta)
    {
        if (!IsShining)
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
        ILightSource.AllOn.Remove(this);
    }
}
