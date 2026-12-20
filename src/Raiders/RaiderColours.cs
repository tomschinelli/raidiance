using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Raidiance.Raiders;

/// <summary>Tells the Raiders of a Party apart by tinting the colour layer of their sprites.</summary>
public static class RaiderColours
{
    private static readonly Color[] All =
    [
        new("e39a3b"),
        new("4fa3d9"),
        new("d9647a"),
        new("7fbf5a"),
        new("b184d6"),
        new("e0d27a"),
        new("5cc7b2"),
        new("d8d8e0"),
    ];

    public static int Count => All.Length;

    public static Color Get(int number) => All[number];

    /// <summary>The first that no one has, or that the fewest have once every colour is taken.</summary>
    public static int LeastWorn(IReadOnlyCollection<int> worn) =>
        Enumerable.Range(0, Count).MinBy(number => worn.Count(other => other == number));
}
