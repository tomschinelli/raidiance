using System.Collections.Generic;
using Godot;

namespace Raidiance.Enemies;

/// <summary>
/// A path through the Level. It is a list of corners, and the Enemy walks in a straight line from one corner to the
/// next.
/// </summary>
/// <remarks>
/// <see cref="Paths"/> finds it, and <see cref="Errand"/> follows it.
/// </remarks>
/// <param name="GetsThere">Whether it leads to where it was asked to go, or only as close as one can get.</param>
/// <param name="IsCutShort">Whether it only stops where it does because it is a long way, and may well go on from there.</param>
/// <param name="EntersLight">Whether it goes from the dark into Light somewhere.</param>
public sealed record Path(IReadOnlyList<Vector2> Corners, bool GetsThere, bool IsCutShort, bool EntersLight);
