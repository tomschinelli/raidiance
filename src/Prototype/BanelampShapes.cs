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
    /// <summary>How many cells each grid has on each side.</summary>
    public const int GridSize = 14;

    // The shapes were made for a grid of this size, and are stretched from there.
    private const float MadeForSize = 7;
    private const int Middle = GridSize / 2;
    private const int Last = GridSize - 1;

    private static readonly Dictionary<(BanelampKind Kind, int Mode), IReadOnlyList<Vector2I>> Known = [];

    public static int ModesOf(BanelampKind kind) => kind is BanelampKind.Ring ? 5 : 4;

    /// <param name="mode">From 0. One that this kind does not have counts as its last one.</param>
    public static IReadOnlyList<Vector2I> CellsOf(BanelampKind kind, int mode)
    {
        mode = Mathf.Clamp(mode, 0, ModesOf(kind) - 1);
        if (!Known.TryGetValue((kind, mode), out var cells))
        {
            var all = kind switch
            {
                BanelampKind.Lines => Lines(mode),
                BanelampKind.Ring => Ring(mode),
                BanelampKind.Wedge => Wedge(mode),
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
            Known[(kind, mode)] = cells = [.. all.Where(IsOnGrid).Distinct()];
        }

        return cells;
    }

    // --- Helpers ---

    private static int Stretched(float cells) => Mathf.RoundToInt(GridSize * cells / MadeForSize);

    private static bool IsOnGrid(Vector2I cell) =>
        cell.X is >= 0 and < GridSize && cell.Y is >= 0 and < GridSize;

    /// <summary>Three lines: across, upright, falling and rising.</summary>
    private static IEnumerable<Vector2I> Lines(int mode)
    {
        var apart = Stretched(mode < 2 ? 2 : 3);
        return from step in new[] { -apart, 0, apart }
               from along in Enumerable.Range(0, GridSize)
               select mode switch
               {
                   0 => new Vector2I(along, Middle + step),
                   1 => new Vector2I(Middle + step, along),
                   2 => new Vector2I(along, along + step),
                   _ => new Vector2I(along, Last - along + step),
               };
    }

    /// <summary>A ring without its corners, in each corner of the grid and in the middle.</summary>
    private static IEnumerable<Vector2I> Ring(int mode)
    {
        var side = Stretched(3);
        var far = GridSize - side;
        var corner = mode switch
        {
            0 => new Vector2I(0, 0),
            1 => new Vector2I(far, 0),
            2 => new Vector2I(far, far),
            3 => new Vector2I(0, far),
            _ => new Vector2I(far, far) / 2,
        };
        return from along in Enumerable.Range(1, side - 2)
               from cell in new Vector2I[] { new(along, 0), new(along, side - 1), new(0, along), new(side - 1, along) }
               select corner + cell;
    }

    /// <summary>A wedge that points up, to the right, down or to the left.</summary>
    private static IEnumerable<Vector2I> Wedge(int mode) =>
        from along in Enumerable.Range(0, GridSize)
        let deep = Mathf.Abs(along - Middle) + Stretched(2)
        select mode switch
        {
            0 => new Vector2I(along, deep),
            1 => new Vector2I(Last - deep, along),
            2 => new Vector2I(along, Last - deep),
            _ => new Vector2I(deep, along),
        };
}
