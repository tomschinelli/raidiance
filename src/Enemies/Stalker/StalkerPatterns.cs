using System.Collections.Generic;

namespace Raidiance.Enemies;

/// <summary>
/// The Patterns on the grid of a Stalker and of an Elder Stalker. They are always the same, so that players learn
/// them.
/// </summary>
/// <remarks>
/// To change one, change its rows of text. Each <c>#</c> is a cell of the <see cref="Pattern"/>. A grid with more than
/// one Section has one Pattern for each, in rows from the top left.
/// </remarks>
public static class StalkerPatterns
{
    public static readonly IReadOnlyList<Pattern> Stalker =
    [
        Pattern.FromRows(
            """
            ####.##
            #######
            ######.
            #####..
            #####..
            ####...
            ####...
            """),
    ];

    public static readonly IReadOnlyList<Pattern> ElderStalker =
    [
        // North-west.
        Pattern.FromRows(
            """
            ####...
            ######.
            ####.#.
            ######.
            ######.
            #######
            ####.##
            """),
        // North-east.
        Pattern.FromRows(
            """
            #######
            ...####
            ...####
            ..#####
            .######
            #######
            #######
            """),
        // South-west.
        Pattern.FromRows(
            """
            ..#####
            ..#####
            ..#####
            ..#####
            ..#####
            ..#####
            ..#####
            """),
        // South-east.
        Pattern.FromRows(
            """
            ####...
            ####...
            #######
            #######
            #######
            ####...
            ####...
            """),
    ];
}
