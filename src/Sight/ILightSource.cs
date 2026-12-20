using Godot;

namespace Raidiance.Sight;

/// <summary>All that the rules know of a Light Source, whatever kind it is.</summary>
public interface ILightSource
{
    Vector2 Centre { get; }

    float ReachInTiles { get; }

    /// <summary>The direction it shines in, in radians; only a cone has one.</summary>
    float Facing { get; }

    /// <summary>How wide its Light is, with <see cref="Facing"/> in the middle; 360 is all round.</summary>
    float WidthInDegrees { get; }

    /// <summary>Zero for Light that only reveals.</summary>
    float HurtRadiusInTiles { get; }

    /// <summary>Right at the centre, fading to nothing at the edge of the Hurt Radius.</summary>
    float HurtPerSecondAtCentre { get; }
}
