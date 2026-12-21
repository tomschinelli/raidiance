using System.Collections.Generic;
using Godot;

namespace Raidiance.Enemies;

/// <summary>A way through the Level, as corners to walk to one after the other in straight lines.</summary>
/// <param name="GetsThere">Whether it leads to where it was asked to go, or only as close as one can get.</param>
/// <param name="IsCutShort">Whether it only stops where it does because it is a long way, and may well go on from there.</param>
/// <param name="EntersLight">Whether it goes from the dark into Light somewhere.</param>
public sealed record Path(IReadOnlyList<Vector2> Corners, bool GetsThere, bool IsCutShort, bool EntersLight);
