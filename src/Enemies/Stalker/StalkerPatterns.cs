namespace Raidiance.Enemies;

/// <summary>
/// The Patterns on the grid of a Stalker. They are always the same, so that players learn them.
/// </summary>
/// <remarks>
/// To change one, change its rows of text. Each <c>#</c> is a cell of the <see cref="Pattern"/>.
/// </remarks>
public static class StalkerPatterns
{
    public static readonly Pattern Stalker = Pattern.FromRows(
        """
        ####.##
        #######
        ######.
        #####..
        #####..
        ####...
        ####...
        """);
}
