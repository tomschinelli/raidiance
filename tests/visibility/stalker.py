"""Whom a Stalker notices, when it and its health circle show, and that it blocks a Raider."""

from instances import CLEARLY_VISIBLE, INVISIBLE, LEFT, RIGHT, WINDOW, read_log

# The health circle is meant to be subtle.
CIRCLE_VISIBLE = 0.03


def stalker_pose(name, raider, stalker, notices, shows, lit=None):
    return {"name": name, "raider": raider, "stalker": stalker[:2], "aim": stalker[2], "notices": notices,
            "shows": shows, "lit": shows if lit is None else lit}


# The Raider always looks at the Stalker, which stands outside of any Hurt Radius, or it would retreat.
STALKER_POSES = [
    stalker_pose("Stalker in Darkness faces a lit Raider", (640, 420), (860, 640, 225), notices=True, shows=False),
    stalker_pose("Stalker has its back to a lit Raider", (640, 420), (860, 640, 45), notices=False, shows=False),
    stalker_pose("lit Stalker faces a Raider in Darkness", (860, 640), (640, 420, 45), notices=False, shows=True),
    stalker_pose("Stalker has a Raider in Darkness close behind it", (860, 640), (920, 640, RIGHT), notices=True, shows=False),
    stalker_pose("lit Stalker behind the pillar", (300, 440), (420, 560, 45), notices=False, shows=False, lit=True),
    # Its body ends a few pixels before the Light that passes the pillar.
    stalker_pose("Stalker in Shadow right beside Light", (440, 640), (301, 606, LEFT), notices=False, shows=False),
    stalker_pose("lit Stalker has its back to a lit Raider", (440, 420), (620, 420, RIGHT), notices=False, shows=True),
    stalker_pose("lit Stalker has a lit Raider close behind it", (600, 420), (660, 420, RIGHT), notices=True, shows=True),
    stalker_pose("lit Stalker faces a lit Raider", (440, 420), (620, 420, LEFT), notices=True, shows=True),
]
INSTANCES = [("watcher", WINDOW, (40, 60), STALKER_POSES, "--host")]


def problems_in(logs):
    reports, problems = read_log(logs, "watcher")
    if len(reports) != len(STALKER_POSES) + 2:
        return [*problems, "the Stalker did not finish"]
    gap = reports.pop()["gap"]
    if not reports.pop()["sighting_shows"]:
        problems.append("the debug view does not mark the Sighting")
    if not 27 <= gap <= 31:
        problems.append(f"a Raider who walks into the Stalker should touch it, but is {gap:.1f} px away")

    for wanted, report in zip(STALKER_POSES, reports):
        if (report["state"] in ("chasing 1", "circling 1")) != wanted["notices"]:
            problems.append(f"the Stalker is {report['state']}: {wanted['name']}")
        if report["state"] not in report["rules"]:
            problems.append(f"the debug view does not show the Stalker's state: {wanted['name']}")
        if ("exposed" in report["rules"]) != wanted["lit"]:
            problems.append(f"the Stalker should {'' if wanted['lit'] else 'not '}be exposed: {wanted['name']}")
        if not (report["shows"] > CLEARLY_VISIBLE if wanted["shows"] else report["shows"] < INVISIBLE):
            problems.append(f"the Stalker {'hardly ' if wanted['shows'] else ''}shows: "
                            f"{wanted['name']} ({report['shows']:.3f})")
        # The Stalker is hurt in every pose, and its health circle shows exactly where the Stalker does.
        circle = report["circle_shows" if wanted["shows"] else "circle_shows_anywhere"]
        if not (circle > CIRCLE_VISIBLE if wanted["shows"] else circle < INVISIBLE):
            problems.append(f"the health circle {'hardly ' if wanted['shows'] else ''}shows: "
                            f"{wanted['name']} ({circle:.3f})")
        if wanted["shows"] and report["circle_gap_shows"] > INVISIBLE:
            problems.append(f"the health circle should have a gap where health is gone: {wanted['name']}")
    return problems
