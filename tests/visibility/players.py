"""What two players see of each other, and that the host's rules agree."""

from instances import CLEARLY_VISIBLE, DOWN, INVISIBLE, LEFT, RIGHT, UP, WINDOW, read_log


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
    pose("30 and 90 degrees away from the aim", (440, 420, 30), (600, 420, 90), True, False),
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
INSTANCES = [
    ("host", WINDOW, (40, 60), POSES, "--host"),
    ("guest", WINDOW, (340, 260), POSES, "--join", "127.0.0.1"),
]


def problems_with_rules(wanted, rules):
    problems = []
    for part, (exposure, sight, *_) in rules.items():
        if (exposure == "exposed") != (part not in wanted["unlit"]):
            problems.append(f"the rules say {part} is {exposure}: {wanted['name']}")
        # Raiders have a number as their name. A target dummy in view does not count.
        sees_other = any(name.isdigit() for name in sight.removeprefix("sees ").split(", "))
        if sees_other != wanted["expected"][part]:
            problems.append(f"the rules say {part} {sight}: {wanted['name']}")
    return problems or ([] if rules else ["the host has no rules"])


def problems_in(logs):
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
