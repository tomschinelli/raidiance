using Raidiance.Sight;

namespace Raidiance.Raiders;

/// <summary>
/// What a Raider does while the player holds E beside a Downed Raider. It counts the seconds until the Downed Raider
/// can stand up.
/// </summary>
/// <remarks>
/// <para>Each <see cref="Raider"/> has one, and only the Host uses it. Two Raiders can revive the same Downed Raider.
/// Each one has their own progress, and the first to finish revives.</para>
/// <para>While a Raider revives another, <see cref="LastCheckedInput"/> stops movement and Shots.
/// <see cref="ReviveRing"/> shows the progress.</para>
/// </remarks>
public sealed class Reviving
{
    public const float Seconds = 3;

    private float _secondsHeld;

    /// <summary>The Downed Raider, or no one.</summary>
    public ICharacter? Whom { get; private set; }

    public bool IsUnderway => Whom is not null;

    /// <summary>From 0 to 1.</summary>
    public float Progress => _secondsHeld / Seconds;

    public void Begin(ICharacter downed)
    {
        Whom = downed;
        _secondsHeld = 0;
    }

    /// <summary>For every reason to stop. All progress is lost.</summary>
    public void Cancel()
    {
        Whom = null;
        _secondsHeld = 0;
    }

    /// <returns>Whether it is done just now, so that the Downed Raider must stand up.</returns>
    public bool Tick(float seconds)
    {
        if (Whom is null)
        {
            return false;
        }

        _secondsHeld += seconds;
        var isStillDowned = Whom.IsDowned;
        if (isStillDowned && _secondsHeld < Seconds)
        {
            return false;
        }

        Cancel();
        return isStillDowned;
    }
}
