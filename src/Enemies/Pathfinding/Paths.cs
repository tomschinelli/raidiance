using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Finds the path for an Enemy from one spot to a different spot in the Level. This is the pathfinding of the game.
/// </summary>
/// <remarks>
/// <para>A path goes around obstacles. It also goes around Light, unless that path is much longer. It never goes into a
/// Hurt Radius. If the Enemy is already in a Hurt Radius, the path only goes out of it.</para>
/// <para><see cref="Ground"/> gives the map of the Level. <see cref="GameHost"/> makes one object of this class for
/// all Enemies. Thus, each new Enemy adds only a small quantity of work.</para>
/// </remarks>
public sealed class Paths(ISurroundings surroundings)
{
    /// <summary>A detour of this many tiles is as good as one tile of Light, so it hardly ever crosses any.</summary>
    public const float ShunsLight = 8;

    /// <summary>The same for one that is out to find someone.</summary>
    public const float MindsLight = 2;

    // Enough for a few Rooms. A longer way is found in parts.
    private const int MostSpots = 6000;
    // How far around a goal where no one can stand it looks for the nearest spot where they can.
    private const int StandInWithinSpots = 16;
    // Longer straight lines are left in parts, which looks the same.
    private const int MostSpotsInALine = 24;

    private static readonly Vector2I[] Around =
    [
        new(1, 0), new(0, 1), new(-1, 0), new(0, -1),
        new(1, 1), new(-1, 1), new(-1, -1), new(1, -1),
    ];

    // Between the centres, a little more than what keeps two bodies apart.
    private const float RoomBesideBodyInTiles = 1;

    private readonly Ground _ground = new(surroundings);
    // Kept from one search to the next, because making such large ones anew made the garbage collector stop the game.
    private readonly Dictionary<Vector2I, Reached> _reached = [];
    private readonly PriorityQueue<Vector2I, float> _next = new();
    private IReadOnlyList<Vector2> _bodies = [];

    /// <summary>Goes up whenever something changes that may change the ways through the Level.</summary>
    public int Version => _ground.Version;

    /// <summary>Notices what was moved or switched since the last time. A few times a second is enough.</summary>
    public void Refresh() => _ground.Refresh();

    /// <summary>
    /// The same ways, but for those past someone who stands here. Characters are not in the way otherwise, as they walk on.
    /// </summary>
    public Paths WithBodyAt(Vector2 centre)
    {
        var paths = (Paths)MemberwiseClone();
        paths._bodies = [.. _bodies, centre];
        return paths;
    }

    /// <summary>
    /// Whether lasting Light reaches the spot, or gets so close that it is best to keep off. For Light alone, without
    /// that margin, there is <see cref="LevelOverseer.IsInLastingLight"/>.
    /// </summary>
    public bool IsInOrNearLight(Vector2 spot) => _ground.IsLit(Ground.Nearest(spot)) || IsInLantern(spot);

    public bool HasRoom(Vector2 spot) => HasRoom(Ground.Nearest(spot));

    /// <summary>Whether one can walk there in a straight line without anything in the way.</summary>
    public bool IsOpen(Vector2 from, Vector2 to) => SpotsAlong(from, to).All(HasRoom);

    /// <summary>
    /// The same for a body of this radius that goes exactly along the line. <see cref="IsOpen"/> looks at the spots of
    /// the grid beside it, and so finds no way through a narrow passage unless it runs right along its middle.
    /// </summary>
    public bool IsOpenForBody(Vector2 from, Vector2 to, float radius) => _ground.IsClear(from, to, radius);

    /// <summary>The best way there, or as close as one can get.</summary>
    /// <param name="lightCost">How many tiles in the dark are as good as one in Light.</param>
    /// <param name="mayEndHurt">Whether to go right there even in a Hurt Radius, instead of to the nearest spot outside.</param>
    public Path Find(Vector2 from, Vector2 to, float lightCost, bool mayEndHurt = false)
    {
        var goal = mayEndHurt ? Ground.Nearest(to) : StandInFor(to);
        var found = Search(StartFrom(from), lightCost, spot => spot == goal, goal);
        // Without the spot of the grid it stands beside if that is behind it, or it would turn back each time it looks.
        var isPastFirst = found.Spots.Count > 1
            && from.DistanceTo(Ground.Centre(found.Spots[1])) <= Ground.Centre(found.Spots[0]).DistanceTo(Ground.Centre(found.Spots[1]));
        List<Vector2> places = [from, .. found.Spots.Skip(isPastFirst ? 1 : 0).Select(Ground.Centre)];
        // The goal itself, where one can stand on it, rather than the spot of the grid beside it.
        if (found.IsGoal && goal == Ground.Nearest(to))
        {
            places.Add(to);
        }

        return new Path(Straighten(places), found.IsGoal, found.IsCutShort, EntersLight(found.Spots));
    }

    /// <summary>The nearest spot to walk to in the dark, a little away from the Light, that is good in every other way too.</summary>
    public Vector2? NearestDarkSpot(Vector2 from, Predicate<Vector2> isGood) => NearestSpot(from, spot =>
        !_ground.IsLit(spot) && Around.All(step => !_ground.IsLit(spot + step))
        && IsAwayFromLanterns(spot) && isGood(Ground.Centre(spot)));

    /// <summary>The nearest spot to walk to outside every Hurt Radius.</summary>
    public Vector2? NearestUnhurtSpot(Vector2 from) => NearestSpot(from, spot => _ground.HurtAt(spot) == 0);

    /// <summary>For one that no Hurt Radius lets out: where it hurts least of all it can walk to without going deeper.</summary>
    public Vector2 LeastHarmfulSpot(Vector2 from)
    {
        Search(StartFrom(from), lightCost: 1, isGoal: _ => false, towards: null);
        return Ground.Centre(_reached.Keys.MinBy(_ground.HurtAt));
    }

    // PROTOTYPE: the map leaves the Lanterns out, so a path can lead through their Light. But no one picks a spot in it.
    private bool IsInLantern(Vector2 spot) => surroundings.LightSources.Any(light =>
        light.MovesAllTheTime && !light.IsBrief
        && light.Covers(spot - light.Centre) && !surroundings.IsLightBlocked(light.Centre, spot));

    // Also a little away from it, or an Enemy at its edge counts as there already and stands still, half in the Light.
    private bool IsAwayFromLanterns(Vector2I spot) =>
        Around.Prepend(Vector2I.Zero).All(step => !IsInLantern(Ground.Centre(spot + step)));

    private bool HasRoom(Vector2I spot) => _ground.HasRoom(spot)
        && !_bodies.Any(body => body.DistanceTo(Ground.Centre(spot)) < Tiles.ToPixels(RoomBesideBodyInTiles));

    private Vector2? NearestSpot(Vector2 from, Predicate<Vector2I> isGoal)
    {
        var found = Search(StartFrom(from), lightCost: 1, isGoal, towards: null);
        return found.IsGoal ? Ground.Centre(found.Spots[^1]) : null;
    }

    private Vector2I StartFrom(Vector2 from)
    {
        var nearest = Ground.Nearest(from);
        return Around.Prepend(Vector2I.Zero)
            .Select(step => nearest + step)
            .Where(HasRoom)
            .OrderBy(spot => _ground.HurtAt(spot) > 0)
            .ThenBy(spot => from.DistanceSquaredTo(Ground.Centre(spot)))
            .Cast<Vector2I?>()
            .FirstOrDefault() ?? nearest;
    }

    private Vector2I StandInFor(Vector2 to)
    {
        var nearest = Ground.Nearest(to);
        bool IsFine(Vector2I spot) => HasRoom(spot) && _ground.HurtAt(spot) == 0;
        if (IsFine(nearest))
        {
            return nearest;
        }

        // The nearest where they can, but not on the other side of a wall.
        var steps = Enumerable.Range(-StandInWithinSpots, 2 * StandInWithinSpots + 1).ToArray();
        return (from x in steps
                from y in steps
                let spot = nearest + new Vector2I(x, y)
                orderby to.DistanceSquaredTo(Ground.Centre(spot))
                select (Vector2I?)spot)
            .FirstOrDefault(spot => IsFine(spot!.Value) && !surroundings.IsLineOfSightBlocked(to, Ground.Centre(spot.Value)))
            ?? nearest;
    }

    /// <summary>Spreads out from the start, the best way first. Ends where it got closest if the goal is out of reach.</summary>
    private Found Search(Vector2I start, float lightCost, Predicate<Vector2I> isGoal, Vector2I? towards)
    {
        float Left(Vector2I spot) => towards is { } goal ? StepsBetween(spot, goal) : 0;

        _reached.Clear();
        _reached[start] = new Reached(start, Cost: 0, IsDone: false);
        _next.Clear();
        _next.Enqueue(start, 0);
        var closest = start;
        var doneCount = 0;

        while (_next.TryDequeue(out var spot, out _))
        {
            var here = _reached[spot];
            if (here.IsDone)
            {
                continue;
            }

            _reached[spot] = here with { IsDone = true };
            doneCount++;
            if (isGoal(spot))
            {
                return new Found(WayTo(spot), IsGoal: true, IsCutShort: false);
            }

            closest = Left(spot) < Left(closest) ? spot : closest;
            if (doneCount >= MostSpots)
            {
                return new Found(WayTo(closest), IsGoal: false, IsCutShort: true);
            }

            foreach (var step in Around)
            {
                var neighbour = spot + step;
                var isKnown = _reached.TryGetValue(neighbour, out var known);
                if (known.IsDone || !MayStep(spot, step))
                {
                    continue;
                }

                var cost = here.Cost + StepsBetween(spot, neighbour) * (_ground.IsLit(neighbour) ? lightCost : 1);
                if (!isKnown || cost < known.Cost)
                {
                    _reached[neighbour] = new Reached(spot, cost, IsDone: false);
                    _next.Enqueue(neighbour, cost + Left(neighbour));
                }
            }
        }

        return new Found(WayTo(closest), IsGoal: false, IsCutShort: false);
    }

    private bool MayStep(Vector2I from, Vector2I step)
    {
        var to = from + step;
        if (!HasRoom(to))
        {
            return false;
        }

        var cutsCorner = step.X != 0 && step.Y != 0
            && !(HasRoom(from + new Vector2I(step.X, 0)) && HasRoom(from + new Vector2I(0, step.Y)));
        if (cutsCorner)
        {
            return false;
        }

        var hurt = _ground.HurtAt(to);
        // From inside a Hurt Radius only outwards, or it might go right through.
        return hurt == 0 || hurt < _ground.HurtAt(from);
    }

    private List<Vector2I> WayTo(Vector2I spot)
    {
        List<Vector2I> way = [spot];
        while (_reached[spot].From != spot)
        {
            spot = _reached[spot].From;
            way.Add(spot);
        }

        way.Reverse();
        return way;
    }

    private static float StepsBetween(Vector2I from, Vector2I to)
    {
        var (x, y) = (from - to).Abs();
        return Mathf.Max(x, y) + (Mathf.Sqrt2 - 1) * Mathf.Min(x, y);
    }

    private bool EntersLight(List<Vector2I> spots) =>
        spots.Zip(spots.Skip(1)).Any(step => !_ground.IsLit(step.First) && _ground.IsLit(step.Second));

    /// <summary>Leaves out the places that only follow the grid, and the first one, which is where one stands.</summary>
    private List<Vector2> Straighten(List<Vector2> places)
    {
        List<Vector2> corners = [];
        for (var from = 0; from < places.Count - 1;)
        {
            var to = from + 1;
            var isLit = IsLitOnMap(places[from]) && IsLitOnMap(places[to]);
            while (to + 1 < places.Count
                && to + 1 - from <= MostSpotsInALine
                && IsLitOnMap(places[to + 1]) == isLit
                && IsAsGood(places[from], places[to + 1], isLit))
            {
                to++;
            }

            corners.Add(places[to]);
            from = to;
        }

        return corners;
    }

    private bool IsLitOnMap(Vector2 place) => _ground.IsLit(Ground.Nearest(place));

    private bool IsAsGood(Vector2 from, Vector2 to, bool mayBeLit) => SpotsAlong(from, to).All(spot =>
        HasRoom(spot) && _ground.HurtAt(spot) == 0 && (mayBeLit || !_ground.IsLit(spot)));

    /// <summary>Every spot of the grid right beside the line.</summary>
    private static IEnumerable<Vector2I> SpotsAlong(Vector2 from, Vector2 to)
    {
        // Right on a line of the grid, the spots on either side of it do not matter.
        const float OnTheGrid = 0.01f;
        var spacing = Tiles.ToPixels(Ground.SpacingInTiles);
        var steps = Mathf.CeilToInt(from.DistanceTo(to) / (spacing / 2));
        return Enumerable.Range(0, steps + 1)
            .Select(step => from.Lerp(to, step / Mathf.Max(steps, 1f)) / spacing)
            .SelectMany(place =>
            {
                var topLeft = (Vector2I)(place + Vector2.One * OnTheGrid).Floor();
                var bottomRight = (Vector2I)(place - Vector2.One * OnTheGrid).Ceil();
                Vector2I[] beside = [topLeft, bottomRight, new(topLeft.X, bottomRight.Y), new(bottomRight.X, topLeft.Y)];
                return beside;
            });
    }

    /// <summary>
    /// A spot that the search found: the spot before it, and the cost of the path to it.
    /// </summary>
    /// <param name="From">The spot before it on the best way there, or itself at the start.</param>
    private readonly record struct Reached(Vector2I From, float Cost, bool IsDone);

    /// <summary>
    /// The result of one search: the spots of the path, and if the path gets to the goal.
    /// </summary>
    private readonly record struct Found(List<Vector2I> Spots, bool IsGoal, bool IsCutShort);
}
