using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Raidiance.Prototype;

/// <summary>PROTOTYPE. What the beams of the Raiders do to an Enemy right now. With several Raiders, all of it can happen at once.</summary>
[Flags]
public enum LampEffect
{
    None = 0,

    /// <summary>The shape of a Banelamp fits, and fills its Pattern.</summary>
    Fills = 1,

    /// <summary>A shape fits none of its Patterns.</summary>
    DoesNotFit = 2,

    /// <summary>A Focused beam is on it.</summary>
    InFocus = 4,
}

/// <summary>
/// PROTOTYPE. The grid of one Enemy: its Patterns, how far each one is filled, and which cells the Ward still hides.
/// </summary>
/// <remarks>
/// A few numbers say all of it, and each computer works out the same cells from them. The Host changes them with
/// <see cref="WardHost"/>, and <see cref="Enemies.Stalker.WardNumbers"/> brings them to the others.
/// </remarks>
public sealed class Ward
{
    public const int CellCount = BanelampShapes.GridSize * BanelampShapes.GridSize;

    // The numbers before those of the Patterns.
    private const int SeedIndex = 0;
    private const int OpenShareIndex = 1;
    private const int EffectIndex = 2;
    private const int FirstPatternIndex = 3;

    // The seed travels as a float, which has room for whole numbers up to about 16 million.
    private const int MostSeeds = 1_000_000;

    // The place of each cell in the order in which they open.
    private int[] _turns = [];
    private int _seed;

    public Ward(params IEnumerable<WardPattern> patterns)
    {
        Patterns = [.. patterns];
        ShuffleTurns(seed: 0);
    }

    public IReadOnlyList<WardPattern> Patterns { get; }

    /// <summary>How much of it is open, from 0 to 1.</summary>
    public float OpenShare { get; private set; }

    public LampEffect Effect { get; set; }

    public bool IsWholeGridFilled => Patterns.All(pattern => pattern.IsFilled);

    /// <summary>Whether one sees what is in this cell, because the Ward is open there.</summary>
    public bool IsOpen(Vector2I cell) => _turns[cell.Y * BanelampShapes.GridSize + cell.X] < OpenShare * CellCount;

    /// <summary>Only the Host calls this. The cells open in another order each time.</summary>
    public void Open(float share)
    {
        if (OpenShare == 0)
        {
            ShuffleTurns(Random.Shared.Next(MostSeeds));
        }

        OpenShare = Mathf.Min(1, OpenShare + share);
    }

    /// <summary>Only the Host calls this.</summary>
    public void Close(float share) => OpenShare = Mathf.Max(0, OpenShare - share);

    public float[] ToNumbers() => [_seed, OpenShare, (float)Effect, .. Patterns.Select(pattern => pattern.FilledShare)];

    /// <param name="numbers">From <see cref="ToNumbers"/> of the same Enemy on the computer of the Host.</param>
    public void TakeOver(float[] numbers)
    {
        if (numbers.Length != FirstPatternIndex + Patterns.Count)
        {
            return;
        }

        if (_seed != (int)numbers[SeedIndex])
        {
            ShuffleTurns((int)numbers[SeedIndex]);
        }

        OpenShare = numbers[OpenShareIndex];
        Effect = (LampEffect)numbers[EffectIndex];
        foreach (var (index, pattern) in Patterns.Index())
        {
            pattern.FilledShare = numbers[FirstPatternIndex + index];
        }
    }

    // --- Helpers ---

    private void ShuffleTurns(int seed)
    {
        _seed = seed;
        _turns = [.. Enumerable.Range(0, CellCount)];
        // With a seed, every computer gets the same order.
        new Random(seed).Shuffle(_turns);
    }
}

/// <summary>
/// PROTOTYPE. One Pattern in the grid of an Enemy. It is the shape of one Mode of one <see cref="Banelamp"/>.
/// </summary>
/// <param name="mode">From 0, as in <see cref="BanelampShapes.CellsOf"/>.</param>
public sealed class WardPattern(BanelampKind kind, int mode)
{
    // The place of each cell in the order in which they fill, which is always the same.
    private readonly Dictionary<Vector2I, int> _turns = ShuffledTurns(kind, mode);

    public BanelampKind Kind => kind;

    public int Mode => mode;

    /// <summary>From 0 to 1. It never goes down.</summary>
    public float FilledShare { get; set; }

    public bool IsFilled => FilledShare >= 1;

    public bool Has(Vector2I cell) => _turns.ContainsKey(cell);

    /// <summary>How full one cell of it is, from 0 to 1. One cell after the other fills.</summary>
    public float FilledShareOf(Vector2I cell) => Mathf.Clamp(FilledShare * _turns.Count - _turns[cell], 0, 1);

    // --- Helpers ---

    private static Dictionary<Vector2I, int> ShuffledTurns(BanelampKind kind, int mode)
    {
        Vector2I[] cells = [.. BanelampShapes.CellsOf(kind, mode)];
        new Random((int)kind * 10 + mode).Shuffle(cells);
        return cells.Index().ToDictionary(turn => turn.Item, turn => turn.Index);
    }
}
