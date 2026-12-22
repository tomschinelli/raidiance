"""Checks what two players see of each other, on the pictures drawn in two real windows, that the
host's rules say the same there and all over the test Room, also while five Raiders fire at once, whom a
Stalker notices, when it shows and that it blocks a Raider, and then that Line of Sight lines up with the
walls in a window that is stretched and zoomed. A Raider who is struck must see the red edge and the health bar
without any pixel getting darker.

Needs a screen and a graphics card.
Fails on any wrong picture and on any error an instance logs.

With --only PART it checks just that part, for trying things out; run all of them before you are done.

With --shoot X,Y it only photographs one spot instead: one Raider stands at X,Y of the test Room, presses
--press ACTION if given, and the window is saved as a PNG to --out PATH or a temporary file.
--stalker X,Y,DEGREES stands a Stalker there, facing that way (0 is right, 90 down), for the Raider to look at,
and --health SHARE hurts it until that share is left, such as 0.4. --close-up enlarges the Stalker, or else the Raider.
"""

import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
PROBE = "res://tests/visibility/probe.tscn"
TIMEOUT_SECONDS = 70
RIGHT, DOWN, LEFT, UP = 0, 90, 180, 270

# How much a Raider changes the colour of the pixel it stands on, from 0 to 1.
CLEARLY_VISIBLE = 0.1
INVISIBLE = 0.004
# The most that any pixel may get darker, in the 255 steps of a colour, for the pictures to count as the same.
NOT_DARKER = 0.005
# What the red edge adds to its edge's red, on average: at its strongest, at its weakest and when only faint.
FLASH_RED = 0.2
FLASH_FAR_SIDE_AT_MOST = 0.5
FAINT_RED = 0.05
# The health circle is meant to be subtle.
CIRCLE_VISIBLE = 0.03

# How much of its brightness a lit spot keeps under Line of Sight, from 0 to 1.
LOOKS_IN_VIEW = 0.9
LOOKS_HIDDEN = 0.3
CLEARLY_LIT = 0.1


def pose(name, host, guest, host_sees_guest, guest_sees_host, points=None, unlit=(), host_fires=False):
    return {
        "name": name,
        "host": {"at": host[:2], "aim": host[2], "points": points or {}, "fires": host_fires},
        "guest": {"at": guest[:2], "aim": guest[2]},
        "expected": {"host": host_sees_guest, "guest": guest_sees_host},
        "unlit": unlit,
    }


# The test Room's always-on Light Source stands at (512, 384) and reaches 384 px. The switchable one at
# (640, 240) is off and only casts Shadow; the cone from the wall shines east of the divider.
POINTS = {
    "lit floor": (420, 590),
    "wall top": (376, 500),
    "dark floor left": (250, 700),
    "dark floor right": (860, 640),
}
POSES = [
    pose("face to face in Light", (440, 420, RIGHT), (600, 420, LEFT), True, True),
    pose("guest has their back to the host", (440, 420, RIGHT), (600, 420, RIGHT), True, False),
    pose("30 and 82 degrees away from the aim", (440, 420, 30), (600, 420, 98), True, False),
    pose("both lit, with a pillar between them", (300, 440, 45), (420, 560, 225), False, False),
    pose("same lit host, seen past the pillar", (300, 440, LEFT), (560, 440, LEFT), False, True),
    pose("same lit guest, seen past the pillar", (600, 560, LEFT), (420, 560, LEFT), True, False),
    pose("guest in Darkness", (640, 600, 32), (800, 700, 212), False, True, unlit=("guest",)),
    # The guest looks at the host, who stands in Darkness and fires away from them.
    pose("host in Darkness", (860, 640, RIGHT), (700, 560, 27), False, False, unlit=("host",)),
    pose("host fires in Darkness", (860, 640, RIGHT), (700, 560, 27), False, True, host_fires=True),
    pose("both in Shadow of the pillar", (200, 563, RIGHT), (288, 563, UP), False, False, unlit=("host", "guest")),
    pose("lit guest far away", (100, 384, RIGHT), (620, 384, RIGHT), True, False, unlit=("host",)),
    pose("looking left", (640, 640, LEFT), (640, 400, UP), False, False, POINTS),
    pose("looking right", (640, 640, RIGHT), (640, 400, UP), False, False, POINTS),
]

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

# Large enough for the window to stretch its content and for the camera to zoom in.
SCALED_WINDOW = (1700, 950)
SCALED_ZOOM = 2


def edge_pose(name, at, in_view, hidden):
    return {"name": name, "at": at, "points": {"in view": in_view, "hidden": hidden}}


# Each pair of lit points lies about 5 px to either side of where the pillar at (320, 480) to
# (384, 544) ends the view, so that a mask 8 px (16 on the screen) off gets one of them wrong.
EDGE_POSES = [
    edge_pose("level sight edge", (260, 488), in_view=(430, 460), hidden=(430, 471)),
    edge_pose("upright sight edge", (376, 420), in_view=(403, 580), hidden=(392, 580)),
    # The other edges point at the Raider, so they stay put when the mask is scaled around them.
    edge_pose("far side of the pillar", (260, 488), in_view=(379, 512), hidden=(389, 512)),
    edge_pose("far side of the pillar, from below", (352, 600), in_view=(370, 485), hidden=(370, 475)),
]


# In pixels between the spots where the rules are compared with the picture.
SWEEP_SPACING = 12
# Light, Shadow and the view all have soft edges, where the rules have to pick one side.
SOFT_EDGE = 24
# Between the floor in Twilight and the faintest Light, and halfway from hidden to in view.
LOOKS_LIT = 0.022
LOOKS_SEEN = 0.55
# Below this, Twilight makes up too much of a lit spot to tell how far it is dimmed.
TOO_FAINT = 0.04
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


def start(logs, part, size, position, poses, *options):
    environment = os.environ | {"PROBE_PART": part, "PROBE_POSES": json.dumps(poses)}
    with (logs / f"{part}.log").open("w") as output:
        return subprocess.Popen(
            [shutil.which("godot"), "--path", str(PROJECT), "--resolution", "{}x{}".format(*size),
             "--position", "{},{}".format(*position), PROBE, "--", *options],
            stdout=output, stderr=subprocess.STDOUT, env=environment)


def run_together(logs, *instances):
    processes = []
    try:
        for instance in instances:
            processes.append(start(logs, *instance))
        for process in processes:
            process.wait(TIMEOUT_SECONDS)
    finally:
        for process in processes:
            if process.poll() is None:
                process.kill()
                process.wait()


def read_log(logs, part):
    lines = (logs / f"{part}.log").read_text(encoding="utf-8", errors="replace").splitlines()
    errors = [line for line in lines if "ERROR" in line]
    problems = [f"{part} logged {len(errors)} errors, first: {errors[:1]}"] if errors else []
    return [json.loads(line[6:]) for line in lines if line.startswith("PROBE ")], problems


def problems_with_rules(wanted, rules):
    problems = []
    for part, (exposure, sight, *_) in rules.items():
        if (exposure == "exposed") != (part not in wanted["unlit"]):
            problems.append(f"the rules say {part} is {exposure}: {wanted['name']}")
        if (sight != "sees no one") != wanted["expected"][part]:
            problems.append(f"the rules say {part} {sight}: {wanted['name']}")
    return problems or ([] if rules else ["the host has no rules"])


def problems_between_players(logs):
    problems = []

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    for part in ("host", "guest"):
        reports, errors = read_log(logs, part)
        problems += errors
        poses = {report["pose"]: report for report in reports if "pose" in report}
        walks = [report for report in reports if "walked" in report]
        if len(poses) != len(POSES) or not walks:
            problems.append(f"{part} did not finish")
            continue

        for wanted in POSES:
            shows = poses[wanted["name"]]["other_shows"]
            if wanted["expected"][part]:
                expect(shows > CLEARLY_VISIBLE, f"{part} cannot see the other: {wanted['name']} ({shows:.3f})")
            else:
                expect(shows < INVISIBLE, f"{part} sees the other: {wanted['name']} ({shows:.3f})")

        if part == "host":
            for wanted in POSES:
                problems += problems_with_rules(wanted, poses[wanted["name"]]["rules"])
            left, right = (poses[name]["brightness"] for name in ("looking left", "looking right"))
            expect(0 < left["dark floor left"] < 0.05, "Twilight should be faint but not black")
            expect(right["dark floor left"] < left["dark floor left"], "it should be darker than Twilight behind you")
            expect(right["dark floor left"] < right["lit floor"] < left["lit floor"] / 2,
                   "a lit floor behind you should only glow faintly")
            expect(left["wall top"] > 2 * right["wall top"], "the top of a wall in front of you should be visible")
            expect(right["dark floor right"] > left["dark floor right"], "Twilight should show in front of you")
        else:
            expect(not any(pose["rules"] for pose in poses.values()), "the rules should run on the host only")
            expect(walks[0]["walked"] > 100, f"the host stopped moving out of view ({walks[0]['walked']:.0f} px)")
            expect(walks[0]["largest_step"] < 32, f"the host jumped {walks[0]['largest_step']:.0f} px out of view")
            expect(walks[0]["shows_at_once"] > CLEARLY_VISIBLE, "the walking host popped in late")
    return problems


def problems_with_stalker(logs):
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


def problems_with_health_display(logs):
    reports, problems = read_log(logs, "sufferer")
    if len(reports) != 3:
        return [*problems, "the Raider did not finish being struck"]

    full, flash, faint = reports
    for report in reports:
        if report["darkest"] > NOT_DARKER:
            problems.append(f"the health display darkens the view by {report['darkest']:.3f}: {report['pose']}")
        if abs(report["middle"]) > NOT_DARKER:
            problems.append(f"the health display changes the middle of the view: {report['pose']}")
    if not CLEARLY_VISIBLE / 4 < full["bar"] < CLEARLY_VISIBLE * 2:
        problems.append(f"the bar should be there but dim at full health ({full['bar']:.3f})")
    if flash["bar"] <= full["bar"]:
        problems.append("the bar should show more clearly once hurt")
    if any(red > NOT_DARKER for red in full["edges"].values()):
        problems.append(f"the edge should not be red at full health: {full['edges']}")

    towards, away = flash["edges"]["right"], flash["edges"]["left"]
    if towards < FLASH_RED:
        problems.append(f"the edge hardly flashes towards the Strike ({towards:.3f})")
    if away > towards * FLASH_FAR_SIDE_AT_MOST:
        problems.append(f"the edge should flash less on the far side: {flash['edges']}")
    if any(red < FAINT_RED or red > towards for red in faint["edges"].values()):
        problems.append(f"the edge should be faintly red all round in the last third: {faint['edges']}")
    return problems


def problems_in_scaled_window(logs):
    reports, problems = read_log(logs, "alone")
    if len(reports) != len(EDGE_POSES):
        return [*problems, "the scaled window did not finish"]

    for report in reports:
        size, stretch, zoom = report["window"], report["stretch"], report["zoom"]
        if tuple(size) != SCALED_WINDOW or abs(stretch - 1) < 0.1 or abs(zoom - SCALED_ZOOM) > 0.01:
            return [*problems, f"the window was not scaled as intended: {size}, stretch {stretch:.2f}, zoom {zoom:.2f}"]

        for point, unlimited in report["without_line_of_sight"].items():
            where = f"{report['pose']}, {point}"
            if unlimited < CLEARLY_LIT:
                problems.append(f"too dark to judge in the scaled window: {where} ({unlimited:.3f})")
                continue
            kept = report["brightness"][point] / unlimited
            as_expected = kept > LOOKS_IN_VIEW if point == "in view" else kept < LOOKS_HIDDEN
            if not as_expected:
                problems.append(f"looks wrong in the scaled window: {where} (keeps {kept:.2f} of its brightness)")
    return problems


def problems_in_sweep(logs):
    reports, problems = read_log(logs, "sweeper")
    if len(reports) != len(SWEEP_POSES):
        return [*problems, "the sweep did not finish"]

    for report in reports:
        for rule in ("exposed", "seen"):
            problems += disagreements(report, rule)
    if not reports[-1]["viewer_exposed"]:
        problems.append("the portable Light Source does not expose the Raider who carries it")
    return problems


def problems_in_volley(logs):
    reports, problems = read_log(logs, "volley")
    if len(reports) != VOLLEY_PICTURES:
        return [*problems, "the volley did not finish"]

    for report in reports:
        # A muzzle flash for each and a couple of Shots each, in flight or stopped at the wall.
        if report["weapon_lights"] < 10:
            problems.append(f"only {report['weapon_lights']} Lights from Weapons: {report['pose']}")
        problems += disagreements(report, "exposed")
    return problems


def disagreements(report, rule):
    """Where the rules and the picture disagree on a rule, away from where it changes."""
    spots = {tuple(spot["at"]): spot for spot in report["spots"]}
    answers = {at: spot[rule] for at, spot in spots.items()}
    if min(list(answers.values()).count(answer) for answer in (True, False)) < 100:
        return [f"too few spots to judge {rule}: {report['pose']}"]
    wrong = [at for at, spot in spots.items()
             if looks(rule, spot) not in (answers[at], None) and not is_at_edge(at, answers)]
    if wrong:
        return [f"the rules and the picture disagree on {rule} at {len(wrong)} of {len(spots)} spots, "
                f"first {wrong[0]}: {report['pose']}"]
    return []


def looks(rule, spot):
    """What the picture says, or None where it cannot tell."""
    unlimited = spot["without_line_of_sight"]
    if rule == "exposed" or unlimited <= LOOKS_LIT:
        return unlimited > LOOKS_LIT
    return None if unlimited < TOO_FAINT else spot["brightness"] / unlimited > LOOKS_SEEN


def is_at_edge(at, answers):
    """Whether the rules give another answer close by."""
    steps = range(-SOFT_EDGE, SOFT_EDGE + 1, SWEEP_SPACING)
    return any(answers.get((at[0] + x, at[1] + y), answers[at]) != answers[at] for x in steps for y in steps)


# Each part's instances and what judges their logs. One after the other, because each part hosts.
PARTS = {
    "players": ([
        ("host", (1152, 648), (40, 60), POSES, "--host"),
        ("guest", (1152, 648), (340, 260), POSES, "--join", "127.0.0.1"),
    ], problems_between_players),
    "stalker": ([("watcher", (1152, 648), (40, 60), STALKER_POSES, "--host")], problems_with_stalker),
    "health": ([("sufferer", (1152, 648), (40, 60), [], "--host")], problems_with_health_display),
    "scaled": ([("alone", SCALED_WINDOW, (40, 60), EDGE_POSES, "--host")], problems_in_scaled_window),
    "sweep": ([("sweeper", (1152, 648), (40, 60), SWEEP_POSES, "--host")], problems_in_sweep),
    "volley": ([("volley", (1152, 648), (40, 60), VOLLEY_POSES, "--host")], problems_in_volley),
}


def shoot(logs, pose, out):
    out = Path(out or logs.with_name(f"{logs.name}.png")).resolve()
    out.unlink(missing_ok=True)
    try:
        run_together(logs, ("photographer", (1152, 648), (40, 60), [pose | {"out": str(out)}], "--host"))
    except subprocess.TimeoutExpired:
        pass
    _, problems = read_log(logs, "photographer")
    if problems or not out.exists():
        print("FAILED", *problems, f"Logs: {logs}", sep="\n- ")
        return 1
    shutil.rmtree(logs)
    print(out)
    return 0


def numbers(count):
    def parse(text):
        values = [float(number) for number in text.split(",")]
        if len(values) != count:
            raise ValueError
        return values
    parse.__name__ = f"list of {count} numbers"
    return parse


def share(text):
    value = float(text)
    if not 0 < value <= 1:
        raise ValueError
    return value


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--only", metavar="PART", choices=PARTS, help=", ".join(PARTS))
    parser.add_argument("--shoot", metavar="X,Y", type=numbers(2))
    parser.add_argument("--press", metavar="ACTION", default="")
    parser.add_argument("--stalker", metavar="X,Y,DEGREES", type=numbers(3))
    parser.add_argument("--health", metavar="SHARE", type=share, default=1)
    parser.add_argument("--close-up", action="store_true")
    parser.add_argument("--out", metavar="PATH")
    arguments = parser.parse_args()

    subprocess.run(["dotnet", "build", "--verbosity", "quiet", "-nologo"], cwd=PROJECT, check=True)
    # A fresh clone has none of the art imported yet, and running the game does not import it.
    subprocess.run([shutil.which("godot"), "--headless", "--path", str(PROJECT), "--import"],
                   capture_output=True, check=True)
    logs = Path(tempfile.mkdtemp(prefix="raidiance-visibility-"))
    if arguments.shoot:
        pose = {"at": arguments.shoot, "press": arguments.press, "stalker": arguments.stalker,
                "health": arguments.health, "close_up": arguments.close_up}
        return shoot(logs, pose, arguments.out)
    parts = {arguments.only: PARTS[arguments.only]} if arguments.only else PARTS
    try:
        for instances, _ in parts.values():
            run_together(logs, *instances)
        problems = [problem for _, problems_in in parts.values() for problem in problems_in(logs)]
    except subprocess.TimeoutExpired:
        problems = ["gave up waiting for the game to stop"]

    if problems:
        print("FAILED", *problems, f"Logs: {logs}", sep="\n- ")
        return 1
    shutil.rmtree(logs)
    if arguments.only:
        print(f"Passed, but only the part {arguments.only}")
        return 0
    print(f"Passed with {len(POSES)} poses, {len(STALKER_POSES)} with a Stalker and {len(EDGE_POSES)} in a scaled window, "
          f"and a sweep from {len(SWEEP_POSES)} viewpoints, also during a volley")
    return 0


if __name__ == "__main__":
    sys.exit(main())
