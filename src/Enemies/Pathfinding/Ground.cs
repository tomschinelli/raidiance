using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// A map of the Level for Enemies. It tells where an Enemy has space to stand, where there is Light, and where Light
/// hurts.
/// </summary>
/// <remarks>
/// The map is a grid of spots that are half a tile apart. Thus, there is a spot in the middle of each tile. The class
/// calculates a spot only when <see cref="Paths"/> asks for it. It keeps the result until a wall, a crate or a Light
/// Source changes. It ignores the short Light of a Weapon.
/// </remarks>
internal sealed class Ground(ISurroundings surroundings)
{
    public const float SpacingInTiles = 0.5f;

    // A little more than the body of an Enemy, and less than half a tile, so that it fits through gaps of one tile.
    private const float RoomInTiles = 0.47f;

    private readonly Dictionary<Vector2I, bool> _room = [];
    private readonly Dictionary<Vector2I, Light> _light = [];
    private IReadOnlyList<Obstacle> _obstacles = [];
    private LastingLight _lastingLight = new([], []);

    /// <summary>Goes up with every change.</summary>
    public int Version { get; private set; }

    public static Vector2 Centre(Vector2I spot) => (Vector2)spot * Tiles.ToPixels(SpacingInTiles);

    public static Vector2I Nearest(Vector2 place) => (Vector2I)(place / Tiles.ToPixels(SpacingInTiles)).Round();

    /// <summary>Notices what changed since the last time.</summary>
    public void Refresh()
    {
        var obstacles = surroundings.Obstacles;
        // PROTOTYPE: without the Lanterns. Else every Enemy would find its path anew all the time.
        LightWithMargin[] lights =
        [
            .. surroundings.LightSources.Where(light => !light.IsBrief && !light.MovesAllTheTime).Select(LightWithMargin.Around),
        ];
        var isMoved = !obstacles.SequenceEqual(_obstacles);
        if (Version > 0 && !isMoved && lights.SequenceEqual(_lastingLight.LightSources))
        {
            return;
        }

        if (isMoved)
        {
            _obstacles = obstacles;
            _room.Clear();
        }

        _lastingLight = new LastingLight(lights, [.. obstacles.Where(obstacle => obstacle.CastsShadow)]);
        _light.Clear();
        Version++;
    }

    public bool HasRoom(Vector2I spot)
    {
        if (!_room.TryGetValue(spot, out var hasRoom))
        {
            _room[spot] = hasRoom = HasRoomAt(Centre(spot));
        }

        return hasRoom;
    }

    /// <summary>Whether lasting Light reaches it, with a margin around the Light.</summary>
    public bool IsLit(Vector2I spot) => LightAt(spot).IsLit;

    /// <summary>How strongly Light hurts there, as damage per second.</summary>
    public float HurtAt(Vector2I spot) => LightAt(spot).Hurt;

    private bool HasRoomAt(Vector2 place) => IsClear(place, place, Tiles.ToPixels(RoomInTiles));

    /// <summary>Whether a circle can move in a straight line from one spot to the other without touching anything.</summary>
    public bool IsClear(Vector2 from, Vector2 to, float radius)
    {
        // By number, because an enumerator would be garbage.
        for (var number = 0; number < _obstacles.Count; number++)
        {
            if (_obstacles[number].IsInTheWay && _obstacles[number].IsWithin(from, to, radius))
            {
                return false;
            }
        }

        return true;
    }

    private Light LightAt(Vector2I spot)
    {
        if (!_light.TryGetValue(spot, out var light))
        {
            var isLit = _lastingLight.Overseer.IsExposed(Centre(spot));
            _light[spot] = light = new Light(isLit, isLit ? _lastingLight.Overseer.HurtAt(Centre(spot)) : 0);
        }

        return light;
    }

    /// <summary>
    /// The Light at one spot of the map: if there is Light, and how much it hurts.
    /// </summary>
    private readonly record struct Light(bool IsLit, float Hurt);

    /// <summary>
    /// A copy of a Light Source that reaches a small distance more than the real one. Thus, Enemies do not walk along
    /// the edge of the Light.
    /// </summary>
    private sealed record LightWithMargin(
        Vector2 Centre, float ReachInTiles, Spread Spread, float HurtRadiusInTiles, float HurtPerSecondAtCentre) : ILightSource
    {
        private const float MarginInTiles = 0.25f;
        private const float MarginInDegrees = 6;

        public static LightWithMargin Around(ILightSource light) => new(
            light.Centre,
            light.ReachInTiles + MarginInTiles,
            light.Spread with { WidthInDegrees = light.Spread.WidthInDegrees + MarginInDegrees },
            light.HurtRadiusInTiles > 0 ? light.HurtRadiusInTiles + MarginInTiles : 0,
            light.HurtPerSecondAtCentre);
    }

    /// <summary>
    /// Gives the Light Sources of this map to a <see cref="Sight.LevelOverseer"/>. Thus, the same rules for Light apply
    /// here and in the game.
    /// </summary>
    private sealed class LastingLight : ISurroundings
    {
        private readonly LightWithMargin[] _lights;
        private readonly Obstacle[] _castingShadow;

        public LastingLight(LightWithMargin[] lights, Obstacle[] castingShadow)
        {
            (_lights, _castingShadow) = (lights, castingShadow);
            Overseer = new LevelOverseer(this);
        }

        public LevelOverseer Overseer { get; }

        public IEnumerable<ILightSource> LightSources => _lights;

        public IReadOnlyList<Obstacle> Obstacles => _castingShadow;

        public bool IsLightBlocked(Vector2 from, Vector2 to)
        {
            foreach (var obstacle in _castingShadow)
            {
                if (obstacle.IsBetween(from, to))
                {
                    return true;
                }
            }

            return false;
        }

        // It is only asked about Light.
        public bool IsLineOfSightBlocked(Vector2 from, Vector2 to) => throw new NotSupportedException();
    }
}
