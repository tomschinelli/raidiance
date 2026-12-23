namespace Raidiance.Raiders;

/// <summary>
/// What the players see a Raider do. A Raider has one pose at a time.
/// </summary>
/// <remarks>
/// <see cref="Raider"/> selects the pose, and <see cref="RaiderFigure"/> shows it.
/// </remarks>
public enum RaiderPose
{
    HoldingWeapon,
    Carrying,
    Reviving,
    Downed,
}
