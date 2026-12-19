using System;

namespace Raidiance.Levels;

/// <summary>Matches the 2D physics layer names in the project settings.</summary>
[Flags]
public enum PhysicsLayers : uint
{
    Walls = 1 << 0,
    Raiders = 1 << 1,
}
