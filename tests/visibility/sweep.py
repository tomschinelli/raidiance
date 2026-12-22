"""The host's rules agree with the picture all over the test Room, from several viewpoints."""

from floor import SWEEP_SPACING, disagreements
from instances import LEFT, RIGHT, UP, WINDOW, read_log

CARRYING = "in the dark, carrying the portable Light Source"
SWEEP_POSES = [
    {"name": name, "at": at, "aim": aim, "spacing": SWEEP_SPACING, "carries": name == CARRYING}
    for name, at, aim in [
        ("middle, looking left", (640, 400), LEFT),
        ("below, looking up and left", (600, 620), 225),
        ("right, looking down and left", (860, 300), 135),
        ("inside the corner, looking right", (300, 300), RIGHT),
        # Up at the cone from the north wall.
        ("east, looking up", (1000, 340), UP),
        # Beside the divider and out of reach of all other Light. The last one, because the Raider does not put it down.
        (CARRYING, (860, 640), LEFT),
    ]
]
INSTANCES = [("sweeper", WINDOW, (40, 60), SWEEP_POSES, "--host")]


def problems_in(logs):
    reports, problems = read_log(logs, "sweeper")
    if len(reports) != len(SWEEP_POSES):
        return [*problems, "the sweep did not finish"]

    for report in reports:
        for rule in ("exposed", "seen"):
            problems += disagreements(report, rule)
    if not reports[-1]["viewer_exposed"]:
        problems.append("the portable Light Source does not expose the Raider who carries it")
    return problems
