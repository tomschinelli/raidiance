using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Counts the Health of a Raider. Three Strikes make it empty. It comes back if nothing hurts the Raider for some time.
/// </summary>
/// <remarks>
/// <para>The Host has the correct value. The computer of the player uses the same rules between the messages of the
/// Host, so that the bar moves smoothly.</para>
/// <para><see cref="HealthHud"/> shows the value. For the Health of an Enemy, see
/// <see cref="Enemies.EnemyHealth"/>.</para>
/// </remarks>
public sealed class RaiderHealth
{
    public const int StrikesToEmpty = 3;
    public const float UnhurtSeconds = 8;
    public const float RecoverySeconds = 10;

    private const float Empty = 0.001f;

    private float _secondsUnhurt;

    public float Fraction { get; private set; } = 1;

    /// <summary>Takes one Strike's worth. Until a Raider can be Downed, they simply get full health back once it runs out.</summary>
    public void Strike()
    {
        _secondsUnhurt = 0;
        Fraction -= 1f / StrikesToEmpty;
        if (Fraction <= Empty)
        {
            Fraction = 1;
        }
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
