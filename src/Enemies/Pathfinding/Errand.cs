using System.Linq;
using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Moves an Enemy to one spot, or as near to it as possible. It is complete when the Enemy is there, or when something
/// stops the Enemy.
/// </summary>
/// <remarks>
/// <see cref="Paths"/> finds the path. This class then follows the path from corner to corner. When the Level changes,
/// it gets a new path. All behaviors that send an Enemy to a spot use it, such as <see cref="StalkerSearch"/> and
/// <see cref="StalkerWander"/>.
/// </remarks>
/// <param name="lightCost">As for <see cref="Paths.Find"/>.</param>
/// <param name="mayEndHurt">As for <see cref="Paths.Find"/>.</param>
public sealed class Errand(Paths paths, Vector2 goal, float lightCost, bool mayEndHurt = false)
{
    private const float ArrivedWithinInTiles = 0.25f;
    // More than it walks in a tick, but close enough not to cut the corner.
    private const float AtCornerWithinInTiles = 0.15f;
    // Without coming any closer for this long, something is in the way.
    private const float HeldUpSeconds = 0.5f;

    private Path? _path;
    private int _knownVersion;
    private float _distanceAtStart;
    private int _corner;
    private float _closest;
    private float _secondsHeldUp;

    public Vector2 Goal => goal;

    /// <summary>Whether something in the way kept it from coming closer.</summary>
    public bool IsHeldUp => _secondsHeldUp > HeldUpSeconds;

    /// <summary>The way it takes from where it is, looked for if need be.</summary>
    public Path PathFor(ICharacter self)
    {
        if (_path is null || _knownVersion != paths.Version)
        {
            SetOut(self);
        }

        return _path!;
    }

    /// <summary>The direction to walk in, or nothing once there is no use in going on. To be asked once every tick.</summary>
    public Vector2? WalkOn(ICharacter self, float seconds)
    {
        var path = PathFor(self);
        if (HasArrived(self, path))
        {
            var cameCloser = self.Centre.DistanceTo(goal) < _distanceAtStart - Tiles.PixelsPerTile;
            if (!path.IsCutShort || !cameCloser)
            {
                return null;
            }

            SetOut(self);
            path = _path!;
        }

        CountSecondsHeldUp(self, path, seconds);
        return IsHeldUp ? null : self.Centre.DirectionTo(path.Corners[_corner]);
    }

    private void SetOut(ICharacter self)
    {
        _path = paths.Find(self.Centre, goal, lightCost, mayEndHurt);
        _knownVersion = paths.Version;
        _distanceAtStart = self.Centre.DistanceTo(goal);
        _corner = 0;
        _closest = float.PositiveInfinity;
    }

    private bool HasArrived(ICharacter self, Path path)
    {
        while (_corner < path.Corners.Count - 1 && IsWithin(AtCornerWithinInTiles))
        {
            _corner++;
        }

        return _corner == path.Corners.Count - 1 && IsWithin(ArrivedWithinInTiles);

        bool IsWithin(float tiles) => self.Centre.DistanceTo(path.Corners[_corner]) <= Tiles.ToPixels(tiles);
    }

    private void CountSecondsHeldUp(ICharacter self, Path path, float seconds)
    {
        var ahead = path.Corners.Skip(_corner).Prepend(self.Centre).ToArray();
        var left = ahead.Zip(ahead.Skip(1), (from, to) => from.DistanceTo(to)).Sum();
        if (left < _closest - 1)
        {
            _closest = left;
            _secondsHeldUp = 0;
        }

        _secondsHeldUp += seconds;
    }
}
