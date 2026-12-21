using Godot;

namespace Raidiance.Raiders;

/// <summary>A sprite whose colour layer, drawn in greys, lies over it in a colour of its own.</summary>
public partial class TintedSprite : AnimatedSprite2D
{
    [Export] private AnimatedSprite2D _colourLayer = null!;

    public Color Tint
    {
        set => _colourLayer.Modulate = value;
    }

    public override void _Process(double delta)
    {
        // Freed at once, or one more in every frame waits for the garbage collector.
        using var animation = Animation;
        _colourLayer.Animation = animation;
        _colourLayer.Frame = Frame;
    }
}
