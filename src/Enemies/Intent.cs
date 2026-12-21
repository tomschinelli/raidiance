using Godot;

namespace Raidiance.Enemies;

/// <summary>What an Enemy wants to do right now; its body then does as much of it as the Level allows.</summary>
/// <param name="Aim">The direction to face, in radians.</param>
public readonly record struct Intent(Vector2 Velocity, float Aim);
