"""What two players see of each other, of the Swords at rest and of one who attacks in Darkness, and that the host's rules agree."""

from instances import CLEARLY_VISIBLE, DOWN, INVISIBLE, LEFT, RIGHT, UP, WINDOW, read_log


def pose(name, host, guest, host_sees_guest, guest_sees_host, points=None, unlit=(), attacker=None):
    return ({"attacker": attacker} if attacker else {}) | {
        "name": name,
        "host": {"at": host[:2], "aim": host[2], "points": points or {}},
        "guest": {"at": guest[:2], "aim": guest[2]},
        "expected": {"host": host_sees_guest, "guest": guest_sees_host},
        "unlit": unlit,
    }

# The test Room's always-on Light Source stands at (512, 384) and reaches 384 px. The switchable one at
# (640, 240) is off and only casts Shadow. The pillar covers (320, 480) to (384, 544).
POINTS = {
    "lit floor": (420, 590),
    "dark floor": (250, 700),
}
FLOOR_IN_VIEW = "guest in Darkness"
FLOOR_BEHIND_PILLAR = "both lit, with a pillar between them"
ATTACKS = "guest attacks in Darkness"
POSES = [
    pose("face to face in Light", (440, 420, RIGHT), (600, 420, LEFT), True, True),
    pose("back to back in Light", (440, 420, LEFT), (600, 420, RIGHT), True, True),
    pose(FLOOR_IN_VIEW, (640, 600, 32), (800, 700, 212), False, True, POINTS, unlit=("guest",)),
    # The same spots. "unlit" and what the host sees are for while the Light of the Swing is on.
    pose(ATTACKS, (640, 600, 32), (800, 700, 212), True, True, attacker="guest"),
    pose("host in Darkness, far from a lit guest", (100, 384, RIGHT), (620, 384, LEFT), True, False, unlit=("host",)),
    pose("both in Shadow of the pillar", (200, 563, RIGHT), (288, 563, UP), False, False, unlit=("host", "guest")),
    pose(FLOOR_BEHIND_PILLAR, (352, 440, 60), (420, 560, 240), False, False, POINTS),
    # The last one, because from here the host walks up, out from behind the pillar.
    # The guest aims to the left, so that their hilt does not stick out past the corner of the pillar.
    pose("lit host behind the pillar, about to walk", (300, 660, UP), (440, 420, LEFT), False, False),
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
        # Raiders have a number as their name. A practice dummy in view does not count.
        sees_other = any(name.isdigit() for name in sight.removeprefix("sees ").split(", "))
        if sees_other != wanted["expected"][part]:
            problems.append(f"the rules say {part} {sight}: {wanted['name']}")
    return problems or ([] if rules else ["the host has no rules"])


def problems_with_attack(part, wanted, seen):
    problems = []
    if seen["other_shows"] <= CLEARLY_VISIBLE:
        problems.append(f"{part} cannot see the other: {wanted['name']} ({seen['other_shows']:.3f})")
    # Only the guest attacks, so the host is still to be seen afterwards.
    afterwards = seen["other_shows_afterwards"]
    if part == "host" and afterwards >= INVISIBLE:
        problems.append(f"{part} still sees the other after the attack ({afterwards:.3f})")
    return problems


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
            if "attacker" in wanted:
                problems += problems_with_attack(part, wanted, poses[wanted["name"]])
                continue
            shows = poses[wanted["name"]]["other_shows"]
            sword_shows = poses[wanted["name"]]["other_sword_shows"]
            own_sword_shows = poses[wanted["name"]]["own_sword_shows"]
            expect(own_sword_shows > INVISIBLE,
                   f"{part} cannot make out their own Sword: {wanted['name']} ({own_sword_shows:.3f})")
            if wanted["expected"][part]:
                expect(shows > CLEARLY_VISIBLE, f"{part} cannot see the other: {wanted['name']} ({shows:.3f})")
                expect(sword_shows > CLEARLY_VISIBLE,
                       f"{part} cannot see the other's Sword: {wanted['name']} ({sword_shows:.3f})")
            else:
                expect(shows < INVISIBLE, f"{part} sees the other: {wanted['name']} ({shows:.3f})")
                expect(sword_shows < INVISIBLE,
                       f"{part} sees the other's Sword: {wanted['name']} ({sword_shows:.3f})")

        if part == "host":
            after = poses[ATTACKS]["rules_afterwards"]
            problems += problems_with_rules(
                {"name": "after the attack", "unlit": ("guest",), "expected": {"host": False, "guest": True}}, after)
            for wanted in POSES:
                problems += problems_with_rules(wanted, poses[wanted["name"]]["rules"])
            in_view, hidden = (poses[name]["brightness"] for name in (FLOOR_IN_VIEW, FLOOR_BEHIND_PILLAR))
            expect(0 < in_view["dark floor"] < 0.05, "Twilight should be faint but not black")
            expect(hidden["dark floor"] < in_view["dark floor"], "it should be darker than Twilight behind a wall")
            expect(hidden["dark floor"] < hidden["lit floor"] < in_view["lit floor"] / 2,
                   "a lit floor behind a wall should only glow faintly")
        else:
            expect(not any(pose["rules"] for pose in poses.values()), "the rules should run on the host only")
            expect(walks[0]["walked"] > 100, f"the host stopped moving out of view ({walks[0]['walked']:.0f} px)")
            expect(walks[0]["largest_step"] < 32, f"the host jumped {walks[0]['largest_step']:.0f} px out of view")
            expect(walks[0]["shows_at_once"] > CLEARLY_VISIBLE, "the walking host popped in late")
    return problems
