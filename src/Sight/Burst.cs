using Godot;

namespace Raidiance.Sight;

/// <summary>Light that hurts all at once where a Shot stops, rather than for as long as it shines.</summary>
/// <param name="Struck">Whoever the Shot hit directly, who is hurt in full; others only by how near they are.</param>
public readonly record struct Burst(Vector2 Centre, float HurtRadiusInTiles, float HurtAtCentre, ICharacter? Struck = null);
