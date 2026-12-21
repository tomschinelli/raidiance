using Godot;

namespace Raidiance.Levels;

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
