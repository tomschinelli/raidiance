using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. The three kinds of <see cref="Banelamp"/>. They differ in their shapes.
/// </summary>
public enum BanelampKind
{
    Lines,
    Ring,
    Wedge,
}

/// <summary>
/// PROTOTYPE. The shape of each Mode of each <see cref="Banelamp"/>, as cells of the grid of an Enemy.
/// </summary>
/// <remarks>
/// They are the shapes of the function <c>shape</c> in <c>enemy_grid.gd</c> on the branch <c>prototype/enemy-grid</c>.
/// </remarks>
public static class BanelampShapes
{
    /// <summary>How many cells a grid can have on each side.</summary>
    public static readonly int[] GridSizes = [7, 14, 21];

    // The shapes were made for a grid of this size, and are stretched from there.
    private const float MadeForSize = 7;

    private static readonly Dictionary<(BanelampKind Kind, int Mode, int GridSize), IReadOnlyList<Vector2I>> Known = [];

    public static int ModesOf(BanelampKind kind) => kind is BanelampKind.Ring ? 5 : 4;

    /// <param name="mode">From 0. One that this kind does not have counts as its last one.</param>
    public static IReadOnlyList<Vector2I> CellsOf(BanelampKind kind, int mode, int gridSize)
    {
        mode = Mathf.Clamp(mode, 0, ModesOf(kind) - 1);
        if (!Known.TryGetValue((kind, mode, gridSize), out var cells))
        {
            var all = kind switch
            {
                BanelampKind.Lines => Lines(mode, gridSize),
                BanelampKind.Ring => Ring(mode, gridSize),
                BanelampKind.Wedge => Wedge(mode, gridSize),
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
            Known[(kind, mode, gridSize)] = cells = [.. all.Where(cell => IsOnGrid(cell, gridSize)).Distinct()];
        }

        return cells;
    }

    // --- Helpers ---

    private static int Stretched(float cells, int gridSize) => Mathf.RoundToInt(gridSize * cells / MadeForSize);

    private static bool IsOnGrid(Vector2I cell, int gridSize) =>
        cell.X >= 0 && cell.X < gridSize && cell.Y >= 0 && cell.Y < gridSize;

    /// <summary>Three lines: across, upright, falling and rising.</summary>
    private static IEnumerable<Vector2I> Lines(int mode, int gridSize)
    {
        var middle = gridSize / 2;
        var apart = Stretched(mode < 2 ? 2 : 3, gridSize);
        return from step in new[] { -apart, 0, apart }
               from along in Enumerable.Range(0, gridSize)
               select mode switch
               {
                   0 => new Vector2I(along, middle + step),
                   1 => new Vector2I(middle + step, along),
                   2 => new Vector2I(along, along + step),
                   _ => new Vector2I(along, gridSize - 1 - along + step),
               };
    }

    /// <summary>A ring in each corner of the grid and in the middle. Only the smallest has corners itself.</summary>
    private static IEnumerable<Vector2I> Ring(int mode, int gridSize)
    {
        var side = Stretched(3, gridSize);
        var far = gridSize - side;
        var corner = mode switch
        {
            0 => new Vector2I(0, 0),
            1 => new Vector2I(far, 0),
            2 => new Vector2I(far, far),
            3 => new Vector2I(0, far),
            _ => new Vector2I(far, far) / 2,
        };
        // The smallest one keeps its corners, or it would be a cross.
        var hasCorners = side <= 3;
        return from along in hasCorners ? Enumerable.Range(0, side) : Enumerable.Range(1, side - 2)
               from cell in new Vector2I[] { new(along, 0), new(along, side - 1), new(0, along), new(side - 1, along) }
               select corner + cell;
    }

    /// <summary>A wedge that points up, to the right, down or to the left.</summary>
    private static IEnumerable<Vector2I> Wedge(int mode, int gridSize) =>
        from along in Enumerable.Range(0, gridSize)
        let deep = Mathf.Abs(along - gridSize / 2) + Stretched(2, gridSize)
        select mode switch
        {
            0 => new Vector2I(along, deep),
            1 => new Vector2I(gridSize - 1 - deep, along),
            2 => new Vector2I(along, gridSize - 1 - deep),
            _ => new Vector2I(deep, along),
        };
}
