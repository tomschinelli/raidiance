using Godot;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>Dark apart from its Twilight, which only shows while playing so that the editor stays bright.</summary>
public partial class Level : Node2D
{
    [Export] public Color Twilight { get; private set; } = Look.DefaultTwilight;

    public override void _Ready()
    {
        AddChild(new CanvasModulate { Color = Twilight });

        // What lies outside Line of Sight is drawn differently depending on whether it is brighter than this.
        var intensity = Mathf.Max(Twilight.R, Mathf.Max(Twilight.G, Twilight.B));
        RenderingServer.GlobalShaderParameterSet("twilight_intensity", intensity);
    }
}
