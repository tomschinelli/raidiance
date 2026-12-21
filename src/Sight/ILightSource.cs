using Godot;

namespace Raidiance.Sight;

/// <summary>All that the rules know of a Light Source, whatever kind it is.</summary>
public interface ILightSource
{
    Vector2 Centre { get; }

    float ReachInTiles { get; }

    /// <summary>All round, unless it is a cone.</summary>
    Spread Spread => Spread.AllRound;

    /// <summary>Zero for Light that only reveals.</summary>
    float HurtRadiusInTiles { get; }

    /// <summary>Right at the centre, fading to nothing at the edge of the Hurt Radius.</summary>
    float HurtPerSecondAtCentre { get; }

    /// <summary>Whether it shines for a moment only, as the Light of a Shot does.</summary>
    bool IsBrief => false;
}
