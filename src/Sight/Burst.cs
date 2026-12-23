using Godot;

namespace Raidiance.Sight;

/// <summary>
/// The damage at the spot where a Shot stops. It hurts one time, not continuously as a Light Source does.
/// </summary>
/// <remarks>
/// <see cref="Weapons.Gun"/> makes it, and <see cref="LevelOverseer"/> calculates how much it hurts each character. For
/// continuous damage, see <see cref="SteadyHurt"/>.
/// </remarks>
/// <param name="DirectHit">Whoever the Shot hit directly, who is hurt in full; others only by how near they are.</param>
public readonly record struct Burst(Vector2 Centre, float HurtRadiusInTiles, float HurtAtCentre, ICharacter? DirectHit = null);
