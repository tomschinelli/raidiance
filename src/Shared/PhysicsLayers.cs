using System;

namespace Raidiance.Shared;

/// <summary>
/// The physics layers of the game. They tell what an object is and what it blocks: movement, Light, Line of Sight or
/// Shots.
/// </summary>
/// <remarks>
/// The names must agree with the 2D physics layer names in the project settings.
/// </remarks>
[Flags]
public enum PhysicsLayers : uint
{
    Walls = 1 << 0,
    Raiders = 1 << 1,
    CastsShadow = 1 << 2,
    BlocksLineOfSight = 1 << 3,
    BlocksShots = 1 << 4,
    Enemies = 1 << 5,
}
