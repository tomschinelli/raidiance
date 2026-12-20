using Godot;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>A placeholder Light Source: fixed, always on and shining all round.</summary>
[Tool]
public partial class LightSource : PointLight2D, ILightSource
{
    private const float BodyRadiusInTiles = 0.25f;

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

    public override void _Draw() => DrawCircle(Vector2.Zero, Tiles.ToPixels(BodyRadiusInTiles), Color);

    private void Resize() => TextureScale = 2 * Tiles.ToPixels(ReachInTiles) / Texture.GetWidth();
}
