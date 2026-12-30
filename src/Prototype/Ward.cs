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
    // The numbers before those of the Patterns. The size of the grid comes after them.
    private const int SeedIndex = 0;
    private const int OpenShareIndex = 1;
    private const int EffectIndex = 2;
    private const int FirstPatternIndex = 3;

    // The seed travels as a float, which has room for whole numbers up to about 16 million.
    private const int MostSeeds = 1_000_000;

    // While a Focused beam opens the Ward, the first cells start to flicker right away. From half of the time on, one
    // cell after the other settles, and the last one when all of it is open.
    private const float LastStartsAt = 0.45f;
    private const float FirstSettlesAt = 0.5f;

    // The place of each cell in the order in which they start to flicker, and in the one in which they settle.
    private int[] _startTurns = [];
    private int[] _settleTurns = [];
    private int _seed;

    public Ward(params IEnumerable<WardPattern> patterns)
    {
        Patterns = [.. patterns];
        StartAnew(BanelampShapes.GridSizes[^1]);
    }

    /// <summary>How many cells it has on each side.</summary>
    public int GridSize { get; private set; }

    public IReadOnlyList<WardPattern> Patterns { get; }

    /// <summary>How far a Focused beam has opened it, from 0 to 1.</summary>
    public float OpenShare { get; private set; }

    /// <summary>How many of its cells have settled, as a share. They only start when it is half open.</summary>
    public float SettledShare => Mathf.Clamp(Mathf.InverseLerp(FirstSettlesAt, 1, OpenShare), 0, 1);

    public LampEffect Effect { get; set; }

    public bool IsWholeGridFilled => Patterns.All(pattern => pattern.IsFilled);

    /// <summary>Whether one sees what is in this cell, because it has settled.</summary>
    public bool IsOpen(Vector2I cell) => _settleTurns[IndexOf(cell)] < SettledShare * _settleTurns.Length;

    /// <summary>Whether the beam works on this cell, but it has not settled yet.</summary>
    public bool IsFlickering(Vector2I cell) =>
        !IsOpen(cell) && OpenShare > LastStartsAt * _startTurns[IndexOf(cell)] / _startTurns.Length;

    /// <summary>Closed and with empty Patterns, at this size.</summary>
    public void StartAnew(int gridSize)
    {
        GridSize = gridSize;
        OpenShare = 0;
        Effect = LampEffect.None;
        ShuffleTurns(seed: 0);
        foreach (var pattern in Patterns)
        {
            pattern.StartAnew(gridSize);
        }
    }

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

    public float[] ToNumbers() => [_seed, OpenShare, (float)Effect, .. Patterns.Select(pattern => pattern.FilledShare), GridSize];

    /// <param name="numbers">From <see cref="ToNumbers"/> of the same Enemy on the computer of the Host.</param>
    public void TakeOver(float[] numbers)
    {
        if (numbers.Length != FirstPatternIndex + Patterns.Count + 1)
        {
            return;
        }

        // It comes with the numbers, so that they always fit the cells, also if the option arrives sooner or later.
        if (GridSize != (int)numbers[^1])
        {
            StartAnew((int)numbers[^1]);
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

    private int IndexOf(Vector2I cell) => cell.Y * GridSize + cell.X;

    private void ShuffleTurns(int seed)
    {
        _seed = seed;
        _startTurns = [.. Enumerable.Range(0, GridSize * GridSize)];
        _settleTurns = [.. _startTurns];
        // With a seed, every computer gets the same order.
        var random = new Random(seed);
        random.Shuffle(_startTurns);
        random.Shuffle(_settleTurns);
    }
}

/// <summary>
/// PROTOTYPE. One Pattern in the grid of an Enemy. It is the shape of one Mode of one <see cref="Banelamp"/>.
/// </summary>
/// <param name="mode">From 0, as in <see cref="BanelampShapes.CellsOf"/>.</param>
public sealed class WardPattern(BanelampKind kind, int mode)
{
    // The place of each cell in the order in which they fill, which is always the same.
    private Dictionary<Vector2I, int> _turns = [];

    public BanelampKind Kind => kind;

    public int Mode => mode;

    /// <summary>From 0 to 1. It only goes down when the grid starts anew.</summary>
    public float FilledShare { get; set; }

    public bool IsFilled => FilledShare >= 1;

    /// <summary>Empty, with the cells for a grid of this size.</summary>
    public void StartAnew(int gridSize)
    {
        FilledShare = 0;
        _turns = ShuffledTurns(kind, mode, gridSize);
    }

    public bool Has(Vector2I cell) => _turns.ContainsKey(cell);

    /// <summary>How full one cell of it is, from 0 to 1. One cell after the other fills.</summary>
    public float FilledShareOf(Vector2I cell) => Mathf.Clamp(FilledShare * _turns.Count - _turns[cell], 0, 1);

    // --- Helpers ---

    private static Dictionary<Vector2I, int> ShuffledTurns(BanelampKind kind, int mode, int gridSize)
    {
        Vector2I[] cells = [.. BanelampShapes.CellsOf(kind, mode, gridSize)];
        new Random((int)kind * 10 + mode).Shuffle(cells);
        return cells.Index().ToDictionary(turn => turn.Item, turn => turn.Index);
    }
}
