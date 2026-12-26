using System;

namespace Raidiance.Raiders;

/// <summary>
/// What a Raider does while the player holds the use key beside a Downed Raider. It counts the seconds, makes the Downed Raider
/// stand up at the end, and stops if there is no one to revive any more.
/// </summary>
/// <remarks>
/// Each <see cref="RaiderHost"/> has one. Two Raiders can revive the same Downed Raider. Each one has their own progress,
/// and the first to finish revives.
/// </remarks>
public sealed class Reviving
{
    public const float Seconds = 3;

    /// <summary>Whenever it starts, gets further or ends.</summary>
    public event Action? Changed;

    private float _secondsHeld;

    /// <summary>The Downed Raider, or no one.</summary>
    public IRevivable? Whom { get; private set; }

    public bool IsUnderway => Whom is not null;

    /// <summary>From 0 to 1.</summary>
    public float Progress => _secondsHeld / Seconds;

    public void ContinueIfStarted(float seconds)
    {
        if (Whom is not { } downed)
        {
            return;
        }

        if (!downed.CanBeRevived)
        {
            Cancel();
            return;
        }

        SetTo(downed, _secondsHeld + seconds);
        if (_secondsHeld >= Seconds)
        {
            Cancel();
            downed.StandUp();
        }
    }

    public void Start(IRevivable downed) => SetTo(downed, 0);

    /// <summary>For every reason to stop. All progress is lost.</summary>
    public void Cancel() => SetTo(null, 0);

    private void SetTo(IRevivable? whom, float secondsHeld)
    {
        Whom = whom;
        _secondsHeld = secondsHeld;
        Changed?.Invoke();
    }
}

/// <summary>
/// Someone whom a Raider can revive. In the game, this is always the <see cref="RaiderHost"/> of a Downed Raider.
/// </summary>
public interface IRevivable
{
    long PlayerId { get; }

    /// <summary>No longer once another Raider was faster, or once their player left the game.</summary>
    bool CanBeRevived { get; }

    void StandUp();
}
