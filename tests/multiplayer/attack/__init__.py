"""A host, a guest and an onlooker attack, in steps that follow each other. Each step is a pair of files in this folder:
swings.gd says what each of them does in it, and swings.py says what must be true of what they saw.

To add a step, add such a pair and its name to STEPS. A step does not rely on the ones before it, and leaves nothing
behind: no full hands, no one Downed, no open menu. The probe puts everyone back in their places, and every Sword is
ready when a step begins. It ends as soon as everyone is done, so let it wait for what happens and not for a fixed
time, and let the three do independent things at once. step.gd has what every step can use:

- until() waits for a condition. Name what it waits for, because a step that gives up reports that for each player.
- until_everyone() waits until all three have got there. Use it before one player acts on what the others must have
  seen, because on a slow PC they see it late, or two things in the same frame.
- swing() is the way to Swing: it waits until everyone saw the Swing end and the next click counts. The bare click() is
  only for a step that tests the click itself.
"""

import time

from player import Player, wait_until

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
# For joining, and then for each step. Before the timeout, so that each part says what it waited for.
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
    # Whoever gave up stays, so that nobody loses the connection before everyone has reported.
    wait_until(lambda: all(player.process.poll() is not None or last_step(player) == "gave up"
                           for player in players.values()),
               "everyone to stop or to give up", deadline)


def last_step(player):
    reports = player.reports()
    return reports[-1]["step"] if reports else None


def problems_in(players):
    problems = [problem for player in players.values() for problem in player.problems_with_errors()]
    reports = {part: {report["step"]: report for report in player.reports()} for part, player in players.items()}
    gave_up = {part: seen["gave up"] for part, seen in reports.items() if "gave up" in seen}
    problems += [f"{part} gave up in the step \"{report['during']}\": {report['doing']}"
                 for part, report in gave_up.items()]
    if gave_up:
        problems += [f"{part} stopped without a word" for part in PARTS if part not in gave_up]
    for step in STEPS:
        name = name_of(step)
        seen = {part: reports[part][name] for part in PARTS if name in reports[part]}
        if len(seen) < len(PARTS) and gave_up:
            # Neither this step nor one after it has anything to judge.
            break
        if len(seen) < len(PARTS):
            problems.append(f"{name}: only {list(seen)} got to the end of it")
        else:
            problems += [f"{name}: {problem}" for problem in step.problems_in(seen)]
    return problems


def name_of(step):
    return step.__name__.rpartition(".")[2]
