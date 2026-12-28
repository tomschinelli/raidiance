using Godot;

namespace Raidiance.Raiders;

/// <summary>
/// Counts the Health of a Raider. Three Strikes make it empty, and then the Raider is Downed. Before that, it comes back
/// if nothing hurts the Raider for some time. A Raider who is revived starts again with one third.
/// </summary>
/// <remarks>
/// <para>There are two for a Raider. <see cref="RaiderHost"/> has the correct one. <see cref="Raider"/> has the one that
/// the player sees, which uses the same rules between the messages of the Host, so that the bar moves smoothly.</para>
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

    /// <summary>Whether it has run out. Then it neither goes down further nor comes back by itself.</summary>
    public bool IsDowned => Fraction <= 0;

    /// <summary>Takes one Strike's worth.</summary>
    public void TakeStrike()
    {
        _secondsUnhurt = 0;
        Fraction -= 1f / StrikesToEmpty;
        if (Fraction <= Empty)
        {
            Fraction = 0;
        }
    }

    /// <summary>
    /// Another Raider brought them back, with one Strike's worth. The rest comes back as it does after being hurt.
    /// </summary>
    public void StandUp() => Set(1f / StrikesToEmpty);

    /// <summary>What the host says it is, which counts as being hurt just now.</summary>
    public void Set(float fraction)
    {
        Fraction = Mathf.Clamp(fraction, 0, 1);
        _secondsUnhurt = 0;
    }

    public void Tick(float seconds)
    {
        if (IsDowned)
        {
            return;
        }

        _secondsUnhurt += seconds;
        var recovering = Mathf.Min(seconds, _secondsUnhurt - UnhurtSeconds);
        if (recovering > 0)
        {
            Fraction = Mathf.Min(1, Fraction + recovering / RecoverySeconds);
        }
    }
}
