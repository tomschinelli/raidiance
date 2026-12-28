namespace Raidiance.Weapons;

/// <summary>
/// Decides when the next <see cref="Swing"/> of a <see cref="Sword"/> starts, and from which side it comes. One click
/// is one Swing. A click that is a little too early waits until the Swing can start. The side changes after each Swing,
/// but not after one that an Enemy stopped.
/// </summary>
/// <remarks>
/// Only the computer of the player who attacks uses it. The other computers get the start and the side in a message.
/// </remarks>
public sealed class NextSwing(float secondsBetweenSwings, float earlyClickSeconds)
{
    private bool _isClicked;
    private float _secondsUntilReady;
    private SwingSide _lastSide;
    private SwingSide _side = SwingSide.Right;

    public void ClickIfNotTooEarly() => _isClicked = _isClicked || _secondsUntilReady <= earlyClickSeconds;

    /// <summary>For when the player cannot attack any more, so that an early click does not count later.</summary>
    public void ForgetClick() => _isClicked = false;

    /// <summary>For when an Enemy stopped the last Swing, so that the next one does not come from the other side.</summary>
    public void ComeFromSameSide() => _side = _lastSide;

    /// <summary>
    /// For each frame. Returns the side from which a Swing starts now, or nothing if none starts.
    /// </summary>
    /// <param name="seconds">How long the last frame took.</param>
    public SwingSide? StartIfClicked(float seconds)
    {
        _secondsUntilReady -= seconds;
        if (!_isClicked || _secondsUntilReady > 0)
        {
            return null;
        }

        _isClicked = false;
        _secondsUntilReady = secondsBetweenSwings;
        _lastSide = _side;
        _side = _side is SwingSide.Right ? SwingSide.Left : SwingSide.Right;
        return _lastSide;
    }
}
