using Godot;

namespace Raidiance.Sight;

/// <summary>
/// A noise in the Level, such as the sound of a Weapon. It has a position and a distance at which Enemies can Sense it.
/// </summary>
/// <remarks>
/// <see cref="ISensing"/> receives it.
/// </remarks>
public readonly record struct NoiseMade(Vector2 At, float LoudnessInTiles);
