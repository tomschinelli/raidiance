"""A lone Raider has no Party List. With company, they read the other's name in the other's colour in a top corner, above
the Darkness, and that the other is Downed once they are."""

from instances import CLEARLY_VISIBLE, WINDOW, read_log

INSTANCES = [("party", WINDOW, (40, 60), [], "--host")]
# How far the closest pixel of the words may be from the colour of the Raider, from 0 to 1.
SAME_COLOUR = 0.03


def problems_in(logs):
    reports, problems = read_log(logs, "party")
    if len(reports) != 3:
        return [*problems, "the Raider did not finish looking at the Party List"]

    alone, standing, downed = reports
    if alone["rows"]:
        problems.append(f"a lone Raider reads a Party List: {alone['rows']}")
    # A Raider without a player has no name, like one whose name is not here yet.
    for report, words in ((standing, "Raider"), (downed, "Raider (Downed)")):
        if report["rows"] != [words]:
            problems.append(f"the Party List reads {report['rows']} instead of {words!r}")
        elif report["shows"] < CLEARLY_VISIBLE or report["off_colour"] > SAME_COLOUR:
            problems.append(f"the Party List does not show in the colour of the other Raider: {report}")
        elif not (report["at"][0] < 0.25 and report["at"][1] < 0.15):
            problems.append(f"the Party List is not in the top left corner, but at {report['at']}")
    return problems
