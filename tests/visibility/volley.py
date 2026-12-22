"""The host's rules agree with the picture while five Raiders fire at once."""

from floor import SWEEP_SPACING, disagreements
from instances import WINDOW, read_log

# Low down east of the divider, where none of the test Room's Light Sources reach, so that all Light comes from Shots.
VOLLEY_POSES = [{
    "name": "five Raiders fire at the same wall",
    "at": (990, 552),
    "apart": 40,
    "parked": (100, 100),
    "area": [(944, 416), (1248, 736)],
    "spacing": SWEEP_SPACING,
}]
VOLLEY_PICTURES = 3
INSTANCES = [("volley", WINDOW, (40, 60), VOLLEY_POSES, "--host")]


def problems_in(logs):
    reports, problems = read_log(logs, "volley")
    if len(reports) != VOLLEY_PICTURES:
        return [*problems, "the volley did not finish"]

    for report in reports:
        # A muzzle flash for each and a couple of Shots each, in flight or stopped at the wall.
        if report["weapon_lights"] < 10:
            problems.append(f"only {report['weapon_lights']} Lights from Weapons: {report['pose']}")
        problems += disagreements(report, "exposed")
    return problems
