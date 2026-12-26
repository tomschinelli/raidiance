using Godot;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// Moves an Enemy directly to a Raider when there is no Darkness in which it can hide. The Enemy goes around obstacles
/// and stops immediately adjacent to the Raider.
/// </summary>
/// <remarks>
/// The Enemy stays out of each Hurt Radius. But if it is already in one and there is no way out, it ignores them.
/// <see cref="StalkerCircle"/> uses this class.
/// </remarks>
public sealed class GoingStraight(LevelOverseer levelOverseer, Paths paths)
{
    // Between the centres, so that their bodies all but touch.
    private const float RightBesideInTiles = 1;
    private const float RaiderMovedInTiles = 1;

    private readonly OffLimits _hurtRadii = OffLimits.HurtRadii(levelOverseer);
    private Errand? _errand;

    /// <summary>The direction to walk in, zero right beside them, or nothing if they are out of reach. To be asked once every tick.</summary>
    public Vector2? WalkOn(ICharacter self, ICharacter raider, float seconds)
    {
        var (from, to) = (self.Centre, raider.Centre);
        if (from.DistanceTo(to) <= Tiles.ToPixels(RightBesideInTiles))
        {
            return Vector2.Zero;
        }

        var isHurt = _hurtRadii.Contains(from);
        if (paths.IsOpen(from, to) && (isHurt || !_hurtRadii.IsOnTheWay(from, to)))
        {
            _errand = null;
            return from.DirectionTo(to);
        }

        return _hurtRadii.Contains(to) ? null : AroundWhatIsInTheWay(self, to, seconds);
    }

    /// <summary>Forgets the way it was going, for when something else has moved it since.</summary>
    public void Interrupt() => _errand = null;

    // --- Helpers ---

    private Vector2? AroundWhatIsInTheWay(ICharacter self, Vector2 raider, float seconds)
    {
        if (_errand is null || _errand.Goal.DistanceTo(raider) > Tiles.ToPixels(RaiderMovedInTiles))
        {
            _errand = new Errand(paths, raider, _hurtRadii.LightCost);
        }

        if (_errand.PathFor(self) is { GetsThere: false, IsCutShort: false })
        {
            return null;
        }

        var heading = _errand.WalkOn(self, seconds);
        _errand = heading is null ? null : _errand;
        return heading;
    }
}
