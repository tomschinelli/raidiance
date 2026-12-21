using Godot;
using Raidiance.Levels;
using Raidiance.Sight;

namespace Raidiance.Enemies;

/// <summary>Going to one spot, straight at it, until it is there or something in the way keeps it from coming closer.</summary>
public sealed class Errand(Vector2 goal)
{
    private const float ArrivedWithinInTiles = 0.25f;
    // Without coming any closer for this long, something is in the way.
    private const float HeldUpSeconds = 0.5f;

    private float _closest = float.PositiveInfinity;
    private float _secondsHeldUp;

    public Vector2 Goal => goal;

    /// <summary>Whether there is no more use in going on. To be asked once every tick.</summary>
    public bool IsOver(ICharacter self, float seconds)
    {
        var distance = self.Centre.DistanceTo(goal);
        if (distance < _closest - 1)
        {
            _closest = distance;
            _secondsHeldUp = 0;
        }

        _secondsHeldUp += seconds;
        return distance <= Tiles.ToPixels(ArrivedWithinInTiles) || _secondsHeldUp > HeldUpSeconds;
    }
}
