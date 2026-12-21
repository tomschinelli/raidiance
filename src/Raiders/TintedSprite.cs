using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// A picture of a part of a Raider, with a second, gray layer on top. The game gives this layer the color of the
/// Raider.
/// </summary>
/// <remarks>
/// <see cref="RaiderColours"/> has the colors.
/// </remarks>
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
