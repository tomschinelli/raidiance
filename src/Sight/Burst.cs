using Godot;

namespace Raidiance.Sight;

/// <summary>Light that hurts all at once where a Shot stops, rather than for as long as it shines.</summary>
public readonly record struct Burst(Vector2 Centre, float HurtRadiusInTiles, float HurtAtCentre);
