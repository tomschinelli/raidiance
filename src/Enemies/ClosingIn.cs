using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>
/// How an Enemy without any Darkness to go to goes for a Raider: straight at them, or around what is in the way, until
/// it is right beside them. It keeps out of Hurt Radii, unless it stands in one with no way out: then it has
/// nothing to lose.
/// </summary>
public sealed class ClosingIn(LevelOverseer levelOverseer, Paths paths)
{
    // Between the centres, so that their bodies all but touch.
    private const float RightBesideInTiles = 1;
    private const float RaiderMovedInTiles = 1;

    private readonly OffLimits _hurtRadii = new(spot => levelOverseer.HurtAt(spot) > 0, lightCost: 1);
    private Errand? _errand;

    /// <summary>The direction to walk in, zero right beside them, or nothing if they are out of reach. To be asked once every tick.</summary>
    public Vector2? Heading(ICharacter self, ICharacter raider, float seconds)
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

        var heading = _errand.Heading(self, seconds);
        _errand = heading is null ? null : _errand;
        return heading;
    }

    /// <summary>Forgets the way it was going, for when something else has moved it since.</summary>
    public void Interrupt() => _errand = null;
}
