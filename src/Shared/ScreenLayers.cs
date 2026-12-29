namespace Raidiance.Shared;

/// <summary>
/// The layers of the screen during a Raid. A higher layer is drawn over a lower one.
/// </summary>
/// <remarks>
/// The cover of <see cref="Sight.LineOfSight"/> hides what is outside Line of Sight. It is in a layer below
/// <see cref="GridsOfEnemies"/>.
/// </remarks>
public static class ScreenLayers
{
    /// <summary>For the grids of Enemies. The scene of the practice dummy sets this number.</summary>
    public const int GridsOfEnemies = 2;

    /// <summary>For what the player always sees, such as their Health.</summary>
    public const int AboveTheCover = 3;

    /// <summary>For the Raid's Esc menu, over everything else.</summary>
    public const int RaidMenu = 4;
}
