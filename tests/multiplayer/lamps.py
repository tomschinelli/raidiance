"""PROTOTYPE. A Host and a player who joined in the Lobby use their Lanterns and Banelamps, and the Host changes options.
After each step, what the two computers show of both Raiders has to be the same, and what the step should lead to.
"""

import math
import time

from player import (
    gather_in_lobby,
    problems_on_the_way,
    reports_by_what,
    start_from_menu,
    wait_until_all_stop,
)

PROBE = "res://tests/multiplayer/lamps_probe.tscn"
GIVE_UP_AFTER_SECONDS = 40
TIMEOUT_SECONDS = 45
PARTS = ("host", "guest")

LANTERN, FOCUS, BANELIGHT, NOTHING = {"Lantern", "Glow"}, {"Focus", "Glow"}, {"Banelight", "Glow"}, set()
WITH_SHAPE = BANELIGHT | {"ShapeOnFloor"}
# In pixels per second.
FULL_SPEED = 240
# In pixels and degrees, as a figure glides after where the Host has it.
PLACE_WITHIN, FACING_WITHIN = 3, 2
# In seconds, from one computer to the other.
ARRIVES_WITHIN = 0.15
VIOLET = "9e59ff"

# What each step leads to: what shines at the Host and at the guest.
SHINES = {
    "start": (LANTERN, LANTERN),
    "host aims": (LANTERN, LANTERN),
    "guest aims": (LANTERN, LANTERN),
    "host focuses": (FOCUS, LANTERN),
    "guest focuses": (FOCUS, FOCUS),
    "both stop focusing": (LANTERN, LANTERN),
    "guest puts out the lantern": (LANTERN, NOTHING),
    "guest focuses in vain": (LANTERN, NOTHING),
    "guest lights the lantern": (LANTERN, LANTERN),
    "nobody has one": (LANTERN, LANTERN),
    "both stop shining": (LANTERN, LANTERN),
    "both take one": (LANTERN, LANTERN),
    "host shines": (BANELIGHT, LANTERN),
    "guest shines": (BANELIGHT, BANELIGHT),
    "guest holds both": (BANELIGHT, FOCUS),
    "both let go": (LANTERN, LANTERN),
    "host swaps": (LANTERN, LANTERN),
    "guest swaps": (LANTERN, LANTERN),
    "both shine": (BANELIGHT, BANELIGHT),
    "host chooses own ways": (BANELIGHT, BANELIGHT),
    "host chooses own colours": (BANELIGHT, BANELIGHT),
    "host shows the shapes": (WITH_SHAPE, WITH_SHAPE),
    "host moves a slider": (WITH_SHAPE, WITH_SHAPE),
    "host slows down the lantern": (WITH_SHAPE, WITH_SHAPE),
    "both are struck while invincible": (WITH_SHAPE, WITH_SHAPE),
    "guest clicks in vain": (WITH_SHAPE, WITH_SHAPE),
    "host presses on the panel": (LANTERN, WITH_SHAPE),
    "both are done": (LANTERN, LANTERN),
    "second raid": (LANTERN, LANTERN),
    "both take one again": (LANTERN, LANTERN),
    "guest is struck": (LANTERN, LANTERN),
}
LINES_AT, RING_AT, WEDGE_AT = [416, 624], [800, 128], [1008, 432]


def play(logs, players, is_slow, port):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    gather_in_lobby(lambda part: start_from_menu("lamps", part, logs, is_slow, port, PROBE, GIVE_UP_AFTER_SECONDS),
                    PARTS, players, deadline)
    wait_until_all_stop(players, deadline)


def degrees_between(one, other):
    return abs((one - other + 180) % 360 - 180)


def problems_in(players):
    seen = reports_by_what(players)
    problems = problems_on_the_way(players, seen)
    if problems:
        return problems

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    for step, shines in SHINES.items():
        host, guest = (seen[viewer][step] for viewer in PARTS)
        for who, lights in zip(PARTS, shines):
            for viewer, sees in (("host", host), ("guest", guest)):
                on = set(sees[who]["lights"])
                expect(on == lights, f"{step}: the {viewer} sees {sorted(on)} at the {who}, not {sorted(lights)}")
            problems.extend(f"{step}: {problem}" for problem in differences(who, host[who], guest[who]))
        for thing in ("banelamps", "options", "panel"):
            expect(host[thing] == guest[thing], f"{step}: the two see other {thing}: {host[thing]} and {guest[thing]}")

    if problems:
        # The rest looks at Lights that may not be there.
        return problems

    for viewer in PARTS:
        problems += [f"for the {viewer}, {problem}" for problem in wrong_for(viewer, seen[viewer])]
    problems += late_changes(seen)
    for who in PARTS:
        problems += other_shaking(who, *(seen[viewer][f"{who} shakes"]["samples"] for viewer in PARTS))
    return problems


# Between what the two computers show of the same Raider.
def differences(who, one, other):
    if set(one["lights"]) != set(other["lights"]):
        return
    if math.dist(one["at"], other["at"]) > PLACE_WITHIN:
        yield f"the {who} is at {one['at']} and at {other['at']}"
    if (one["mode"], one["in_hands"]) != (other["mode"], other["in_hands"]):
        yield f"the {who} has {one['mode']}, {one['in_hands']} and {other['mode']}, {other['in_hands']}"
    for name, light in one["lights"].items():
        same = other["lights"][name]
        # A Focused beam shakes, and is compared over time.
        turned = 0 if name == "Focus" else degrees_between(light["facing"], same["facing"])
        if math.dist(light["at"], same["at"]) > PLACE_WITHIN or turned > FACING_WITHIN:
            yield f"the {name} of the {who} is at {light} and at {same}"
        if (light["colour"], round(light["tiles"], 2)) != (same["colour"], round(same["tiles"], 2)):
            yield f"the {name} of the {who} looks like {light} and like {same}"


def wrong_for(viewer, steps):
    def light(step, who, name):
        return steps[step][who]["lights"][name]

    def lamps(step):
        return {name: (lamp["holder"], lamp["at"], lamp["shows"]) for name, lamp in steps[step]["banelamps"].items()}

    for step, who, name, offset in (("host aims", "host", "Lantern", (200, 110)),
                                    ("guest aims", "guest", "Lantern", (-150, -210)),
                                    ("host shines", "host", "Banelight", (220, -40)),
                                    ("guest shines", "guest", "Banelight", (-120, 160))):
        facing = math.degrees(math.atan2(offset[1], offset[0]))
        if degrees_between(light(step, who, name)["facing"], facing) > FACING_WITHIN:
            yield f"{step}: the {name} goes {light(step, who, name)['facing']:.0f} degrees, not {facing:.0f}"
        if math.dist(light(step, who, name)["at"], steps[step][who]["at"]) > PLACE_WITHIN:
            yield f"{step}: the {name} is not at the {who}"

    on_floor = {"Lines": ("", LINES_AT, True), "Ring": ("", RING_AT, True), "Wedge": ("", WEDGE_AT, True)}
    for step, expected in {
        "start": on_floor,
        "both take one": on_floor | {"Lines": ("host", LINES_AT, False), "Ring": ("guest", RING_AT, False)},
        "host swaps": {"Lines": ("", WEDGE_AT, True), "Ring": ("guest", RING_AT, False), "Wedge": ("host", WEDGE_AT, False)},
        "guest swaps": {"Lines": ("guest", WEDGE_AT, False), "Ring": ("", WEDGE_AT, True), "Wedge": ("host", WEDGE_AT, False)},
        "second raid": on_floor,
        "both take one again": on_floor | {"Lines": ("host", LINES_AT, False), "Ring": ("guest", RING_AT, False)},
    }.items():
        if lamps(step) != expected:
            yield f"{step}: the Banelamps are {lamps(step)}, not {expected}"
    for step, hands in (("start", False), ("both take one", True), ("guest swaps", True)):
        if any(steps[step][who]["in_hands"] != hands for who in PARTS):
            yield f"{step}: the hands of a Raider look wrong"
    # The third Mode with its key, and then the next one.
    if steps["guest shines"]["guest"]["mode"] != 3 or steps["guest swaps"]["guest"]["mode"] != 0:
        yield "the guest has the wrong Mode"

    for step, share in (("host walks while it focuses", 0.5), ("guest walks", 1), ("host walks while it shines", 0.5),
                        ("guest walks slowly", 0.1)):
        if abs(steps[step]["speed"] - share * FULL_SPEED) > 2:
            yield f"{step}: with {steps[step]['speed']:.0f} pixels a second, not {share * FULL_SPEED:.0f}"

    for step, who, tiles in (("host shines", "host", 12), ("guest shines", "guest", 5), ("both shine", "host", 8),
                             ("both shine", "guest", 12), ("host chooses own ways", "host", 4),
                             ("host chooses own ways", "guest", 12), ("host moves a slider", "guest", 24)):
        if abs(light(step, who, "Banelight")["tiles"] - tiles) > 0.01:
            yield f"{step}: the Banelight of the {who} reaches {light(step, who, 'Banelight')['tiles']} tiles, not {tiles}"
    colours = [light("host chooses own colours", who, "Banelight")["colour"] for who in PARTS]
    if light("both shine", "host", "Banelight")["colour"] != VIOLET or VIOLET in colours or colours[0] == colours[1]:
        yield f"the colours of the Banelamps are {colours}"
    if steps["second raid"]["options"] != steps["both are done"]["options"]:
        yield "the options are lost in the second Raid"
    panel = steps["guest clicks in vain"]["panel"]
    if panel != {"Banelamps": [2], "Colour": [1], "Shape in beam": [1], "Invincible": [1], "LinesReach": 24,
                 "LanternSpeed": 0.1}:
        yield f"the panel shows {panel}"
    for step, who, health in (("both are struck while invincible", "host", 1),
                              ("both are struck while invincible", "guest", 1), ("guest is struck", "guest", 0.67)):
        raider = steps[step][who]
        if raider["downed"] or round(raider["health"], 2) != health:
            yield f"{step}: the {who} has {raider['health']:.2f} Health, not {health}, and Downed is {raider['downed']}"

    if viewer == "host":
        left = steps["guest left"]
        ring = left["banelamps"]["Ring"]
        if ring["holder"] or ring["at"] != steps["both take one again"]["guest"]["at"] or "guest" in left:
            yield f"after the guest left, their Banelamp is {ring}"


# What one of them turns on or off shows at once for themselves, and a moment later for the other.
def late_changes(seen):
    for who, other in (PARTS, PARTS[::-1]):
        own, theirs = ([change for change in seen[viewer]["changes"]["list"] if change["who"] == who] for viewer in (who, other))
        if [change["on"] for change in own] != [change["on"] for change in theirs]:
            yield f"the two saw other changes at the {who}: {own} and {theirs}"
            continue
        # The first one is when the Raider appears, which each computer does in its own time.
        delays = [there["time"] - here["time"] for here, there in zip(own[1:], theirs[1:])]
        print(f"lamps: the {other} saw {len(delays)} changes at the {who} after {min(delays) * 1000:.0f} to {max(delays) * 1000:.0f} ms")
        if max(delays) > ARRIVES_WITHIN:
            yield f"the {other} saw a change at the {who} only after {max(delays):.2f} s"


# Both see the same shaking, only a moment apart.
def other_shaking(who, one, other):
    def mean_difference(delay):
        pairs = [(angle, min(other, key=lambda sample: abs(sample[0] - at - delay))) for at, angle in one[10:-20]]
        return sum(degrees_between(angle, nearest[1]) for angle, nearest in pairs) / len(pairs)

    angles = [angle - one[0][1] for _, angle in one]
    apart = min((mean_difference(delay / 1000), delay) for delay in range(-100, 101, 10))
    print(f"lamps: the beam of the {who} shakes by {max(angles) - min(angles):.1f} degrees; "
          f"the two see it {apart[0]:.2f} degrees apart, with {apart[1]} ms between them")
    if max(angles) - min(angles) < 3:
        yield f"the beam of the {who} does not shake"
    if apart[0] > 1:
        yield f"the two see the beam of the {who} shake in other ways: {apart[0]:.1f} degrees apart"
