using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// How much more a Raider can take, as a share of full health. Three Strikes empty it. Left unhurt for a while
/// it fills up again by itself. The host decides it, and the owner's computer runs the same rules between
/// the host's messages, so that the bar fills smoothly.
/// </summary>
public sealed class RaiderHealth
{
    public const int StrikesToEmpty = 3;
    public const float UnhurtSeconds = 8;
    public const float RecoverySeconds = 10;

    private const float Empty = 0.001f;

    private float _secondsUnhurt;

    public float Fraction { get; private set; } = 1;

    /// <returns>Whether it ran out. Until a Raider can be Downed, they simply get full health back.</returns>
    public bool Strike()
    {
        _secondsUnhurt = 0;
        Fraction -= 1f / StrikesToEmpty;
        if (Fraction > Empty)
        {
            return false;
        }

        Fraction = 1;
        return true;
    }

    /// <summary>What the host says it is, which counts as being hurt just now.</summary>
    public void Set(float fraction)
    {
        Fraction = Mathf.Clamp(fraction, 0, 1);
        _secondsUnhurt = 0;
    }

    public void Tick(float seconds)
    {
        _secondsUnhurt += seconds;
        var recovering = Mathf.Min(seconds, _secondsUnhurt - UnhurtSeconds);
        if (recovering > 0)
        {
            Fraction = Mathf.Min(1, Fraction + recovering / RecoverySeconds);
        }
    }
}
