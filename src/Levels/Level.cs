using Godot;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>
/// The root node of a Level. It makes the Level dark and sets the color of its Twilight.
/// </summary>
/// <remarks>
/// The Twilight shows only when the game runs. Thus, the Level stays bright in the editor.
/// </remarks>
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
