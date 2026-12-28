"""A host, a guest and an onlooker attack, in steps that follow each other. Each step is a pair of files in this folder:
swings.gd says what each of them does in it, and swings.py says what must be true of what they saw.

To add a step, add such a pair and its name to STEPS. A step does not rely on the ones before it, and leaves nothing
behind: no full hands, no one Downed, no open menu. The probe puts everyone back in their places, and every Sword is
ready when a step begins. It ends as soon as everyone is done, so let it wait for what happens and not for a fixed
time, and let the three do independent things at once. step.gd has what every step can use.
"""

import time

from player import Player, wait_until, wait_until_all_stop

from . import busy, contact, look, sensed, swings, walls

STEPS = [
    swings,
    look,
    sensed,
    contact,
    busy,
    walls,
]

PROBE = "res://tests/multiplayer/attack/probe.tscn"
TIMEOUT_SECONDS = 60
# For joining, and then for each step. Before the timeout, so that a part says in which step it is stuck.
GIVE_UP_AFTER_SECONDS = 15
PARTS = ["host", "guest", "onlooker"]


def play(logs, players, is_slow, port):
    deadline = time.monotonic() + TIMEOUT_SECONDS

    def start(part, *options):
        players[part] = Player(f"attack_{part}", logs, is_slow, port, PROBE, options, {
            "PROBE_PART": part,
            "PROBE_STEPS": " ".join(name_of(step) for step in STEPS),
            "PROBE_GIVE_UP_AFTER": str(GIVE_UP_AFTER_SECONDS),
        })

    start("host", "--host")
    host = players["host"]
    wait_until(lambda: host.reports() or host.process.poll() is not None, "the host to start", deadline)
    if host.process.poll() is not None:
        raise RuntimeError("the host stopped early; is another game using its port?")
    start("guest", "--join", "127.0.0.1")
    start("onlooker", "--join", "127.0.0.1")
    wait_until_all_stop(players, deadline)


def problems_in(players):
    problems = [problem for player in players.values() for problem in player.problems_with_errors()]
    reports = {part: {report["step"]: report for report in player.reports()} for part, player in players.items()}
    for part, seen in reports.items():
        if "gave up" in seen:
            problems.append(f"{part} gave up in the step \"{seen['gave up']['during']}\"")
    for step in STEPS:
        name = name_of(step)
        seen = {part: reports[part][name] for part in PARTS if name in reports[part]}
        if len(seen) < len(PARTS):
            problems.append(f"{name}: only {list(seen)} got to the end of it")
        else:
            problems += [f"{name}: {problem}" for problem in step.problems_in(seen)]
    return problems


def name_of(step):
    return step.__name__.rpartition(".")[2]
