using Godot;

namespace Raidiance.Sight;

/// <summary>A sound that can be Sensed, made at one spot, and loud enough to carry this far.</summary>
public readonly record struct NoiseMade(Vector2 At, float LoudnessInTiles);
