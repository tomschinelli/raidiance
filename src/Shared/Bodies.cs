using Godot;

namespace Raidiance.Shared;

/// <summary>
/// Adds one function to the bodies of Raiders and Enemies: move, but only if the body has a velocity.
/// </summary>
/// <remarks>
/// Without this check, a character that walks into a body that stands still pushes it away.
/// </remarks>
public static class Bodies
{
    /// <summary>Moves by its velocity. Without one it does nothing, or whoever walks into it would nudge it along.</summary>
    public static void SlideUnlessStill(this CharacterBody2D body)
    {
        if (!body.Velocity.IsZeroApprox())
        {
            body.MoveAndSlide();
        }
    }
}
