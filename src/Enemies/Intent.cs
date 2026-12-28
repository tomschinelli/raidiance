using Godot;

namespace Raidiance.Enemies;

/// <summary>
/// Tells what an Enemy wants to do in this tick: how it moves and in which direction it looks.
/// </summary>
/// <remarks>
/// <see cref="StalkerMind"/> makes the Intent of a Stalker, and <see cref="EnemyHost"/> moves the body with it.
/// Walls can stop the body.
/// </remarks>
/// <param name="Aim">The direction to face, in radians.</param>
public readonly record struct Intent(Vector2 Velocity, float Aim);
