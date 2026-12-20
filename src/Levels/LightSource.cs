using Godot;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>Fixed, always on and shining all round.</summary>
[Tool]
public partial class LightSource : PointLight2D, ILightSource
{
    private float _reachInTiles = 1;

    [Export]
    public float ReachInTiles
    {
        get => _reachInTiles;
        set
        {
            _reachInTiles = value;
            if (IsNodeReady())
            {
                Resize();
            }
        }
    }

    [Export] public float HurtRadiusInTiles { get; private set; }

    [Export] public float HurtPerSecondAtCentre { get; private set; }

    public Vector2 Centre => GlobalPosition;

    public override void _Ready()
    {
        AddToGroup(Groups.LightSources);
        Resize();
    }

    private void Resize() => TextureScale = 2 * Tiles.ToPixels(ReachInTiles) / Texture.GetWidth();
}
