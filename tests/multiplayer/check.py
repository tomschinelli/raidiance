"""Plays a short scripted session with several real instances of the game, without windows.

Covers what `dotnet test` cannot see: connecting, spawning, blocking, forged input, Shots, switching a Light
Source, steady Light hurting a Stalker and stopping a wind-up, one circling and Striking someone, one Sensing Shots and walking around what
was moved into its way, and leaving.
Fails on any wrong outcome and on any error an instance logs.
"""

import argparse
import json
import math
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
PROBE = "res://tests/multiplayer/probe.tscn"
TIMEOUT_SECONDS = 45

# In joining order, which decides the starting spots: the pusher starts right above the bystander.
PARTS = {
    "host": "",
    "pusher": "move_down",
    "bystander": "",
    "walker": "move_left",
    "forger": "",
    "leaver": "",
    "shooter": "",
    # Starts beside the switchable Light Source and presses E once.
    "switcher": "",
}
# Joins once the Light Source is switched on, and leaves as soon as it sees it on too.
LATECOMER = "latecomer"
# The shooter holds the trigger this long, and fires at once and then three times a second.
LEAST_SHOTS = 5
# In pixels, and the same as in the probe.
STALKER_AT = (640, 100)
LISTENER_AT = (1000, 640)
# In seconds, from noticing someone in the middle of the Light.
REACHES_DARKNESS_WITHIN = 4
# In pixels, as the figure and its sound glide after where the host has it.
HEARD_WITHIN = 40
# As far as a Stalker wanders from its starting spot, and a bit.
WANDERS_WITHIN = 4 * 32 + 5
# Anyone further up has walked around what the host moved into the listener's way just before the Shots.
CRATE_TOP = 448

# As slow as a busy CI machine can get, which shows what happens in the wrong order only when frames are far apart.
SLOW_FRAMES_PER_SECOND = 10

ERROR_CONTEXT_LINES = 12


class Player:
    def __init__(self, part, logs, is_slow):
        self.part = part
        self.log = logs / f"{part}.log"
        options = ["--host"] if part == "host" else ["--join", "127.0.0.1"]
        pace = ["--max-fps", str(SLOW_FRAMES_PER_SECOND)] if is_slow else []
        environment = os.environ | {
            "PROBE_PART": part,
            "PROBE_KEYS": PARTS.get(part, ""),
            "PROBE_PARTY_SIZE": str(len(PARTS)),
        }
        with self.log.open("w") as output:
            self.process = subprocess.Popen(
                [shutil.which("godot"), "--headless", "--verbose", *pace, "--path", str(PROJECT), PROBE, "--", *options],
                stdout=output, stderr=subprocess.STDOUT, env=environment)

    def lines(self):
        return self.log.read_text(encoding="utf-8", errors="replace").splitlines()

    def errors(self):
        """The index of each line that logs one."""
        lines = self.lines()
        # Godot reports a sound that still plays when the game quits as a leak, which is no fault of the game.
        # Only --verbose names what leaked, so that anything else still counts.
        leaked = [line for line in lines if line.startswith("Resource still in use: ")]
        only_sounds = leaked and all("res://sounds/" in line for line in leaked)
        return [index for index, line in enumerate(lines) if "ERROR" in line
                and not (only_sounds and f"ERROR: {len(leaked)} resources still in use at exit" in line)]

    def reports(self):
        # The last line may still be half written.
        return [json.loads(line[6:]) for line in self.lines()
                if line.startswith("PROBE ") and line.endswith("}")]


def wait_until(condition, what, deadline):
    while not condition():
        if time.monotonic() > deadline:
            raise TimeoutError(f"gave up waiting for {what}")
        time.sleep(0.05)


def play(logs, players, is_slow):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    for count, part in enumerate(PARTS, start=1):
        players[part] = Player(part, logs, is_slow)
        host = players["host"]
        wait_until(
            lambda: any(len(report["raiders"]) == count for report in host.reports())
            or host.process.poll() is not None,
            f"{part} to appear", deadline)
        if host.process.poll() is not None:
            raise RuntimeError("the host stopped early; is another game using its port?")
    wait_until(lambda: any(report["switchable_on"] for report in players["host"].reports()),
               "the host to switch the Light Source on", deadline)
    players[LATECOMER] = Player(LATECOMER, logs, is_slow)
    for player in players.values():
        wait_until(lambda: player.process.poll() is not None, f"{player.part} to stop", deadline)


def problems_in(players):
    problems = []

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    reports = {part: player.reports() for part, player in players.items()}
    ids = {part: next(r["me"] for r in seen if len(r["raiders"]) == len(PARTS))
           for part, seen in reports.items()
           if part in PARTS and any(len(r["raiders"]) == len(PARTS) for r in seen)}
    for part in PARTS:
        expect(part in ids, f"{part} never saw all {len(PARTS)} Raiders")
    if problems:
        return problems

    complete = [r for r in reports["host"] if r["since_complete"] >= 0]
    first, last = complete[0]["raiders"], complete[-1]["raiders"]

    def moved(part):
        return math.dist(first[ids[part]], last[ids[part]])

    for part in ("host", "bystander", "forger"):
        expect(moved(part) < 0.5, f"{part} stood still but moved {moved(part):.1f} px")

    gap = math.dist(last[ids["pusher"]], last[ids["bystander"]])
    expect(moved("pusher") > 5, "pusher never moved")
    expect(27 <= gap <= 31, f"pusher should touch the bystander, but is {gap:.1f} px away")

    before_last = complete[-3]["raiders"]
    still_going = math.dist(before_last[ids["walker"]], last[ids["walker"]])
    expect(moved("walker") > 100, "walker barely moved")
    expect(still_going < 0.5, "no wall stopped the walker")

    for part in PARTS:
        if part != "leaver":
            # One last report can fall just after the host left, when the Raiders are already gone.
            seen = set(reports[part][-1]["raiders"] or reports[part][-2]["raiders"])
            expect(seen == set(ids.values()) - {ids["leaver"]},
                   f"{part} does not see exactly the Raiders who stayed")

    problems += problems_with_shots(reports, ids)
    problems += problems_with_stalker(reports)
    problems += problems_with_interrupted(reports)
    problems += problems_with_health(reports, ids)
    problems += problems_with_listener(reports["host"], ids["shooter"])
    problems += problems_with_victim(reports)
    problems += problems_with_burning(reports)

    for part in PARTS:
        if part != "leaver":
            expect(reports[part][-1]["lit_dummy_hurt"] > 0,
                   f"{part} never saw Light from a placed Light Source hurt the dummy inside its Hurt Radius")

    for part in [*PARTS, LATECOMER]:
        if part != "leaver":
            expect(reports[part] and reports[part][-1]["switchable_on"],
                   f"{part} does not see the Light Source the switcher switched on")

    for part in PARTS:
        prompts = {report["prompt"] for report in reports[part]} - {""}
        wanted = {"Switch"} if part == "switcher" else set()
        expect(prompts == wanted, f"{part} was prompted with {sorted(prompts)}, not {sorted(wanted)}")

    for part, player in players.items():
        lines = player.lines()
        errors = player.errors()
        # With the lines after it, the first error shows its stack trace, so its log rarely needs opening.
        expect(not errors, f"{part} logged {len(errors)} errors, first:\n" + "\n".join(
            lines[errors[0]:errors[0] + ERROR_CONTEXT_LINES] if errors else []))
        if part not in ("host", "leaver", LATECOMER):
            expect("The connection to the host ended" in player.lines(),
                   f"{part} was not told that the host left")
    return problems


def problems_with_shots(reports, ids):
    """Everyone must see the Shots stop where the host's did, and the dummy take what the host gave it."""
    problems = []
    decided = reports["host"][-1]["shots"]
    if len(decided) < LEAST_SHOTS:
        problems.append(f"the host saw only {len(decided)} Shots")
    if any(not shot.startswith(ids["shooter"] + "/") for shot in decided):
        problems.append(f"someone other than the shooter fired: {sorted(decided)}")
    if not reports["host"][-1]["dummy_hurt"] > 0:
        problems.append("no Shot hurt the dummy")

    for part in PARTS:
        if part in ("host", "leaver"):
            continue
        seen = reports[part][-1]["shots"]
        if seen.keys() != decided.keys():
            problems.append(f"{part} saw other Shots than the host: {sorted(seen)}")
        elif any(math.dist(seen[shot], decided[shot]) > 1 for shot in decided):
            problems.append(f"{part} saw Shots stop elsewhere than the host decided")
        hurt, decided_hurt = reports[part][-1]["dummy_hurt"], reports["host"][-1]["dummy_hurt"]
        if abs(hurt - decided_hurt) > 0.01:
            problems.append(f"{part} saw the dummy take {hurt:.2f}, the host {decided_hurt:.2f}")
    return problems


def problems_with_stalker(reports):
    """It must circle Raiders from outside the Light and Strike them, and be seen and heard in the same place by everyone."""
    problems = []
    decided = reports["host"][-1]
    circling = [report for report in reports["host"] if report["stalker_state"].startswith("circling ")]
    if not circling:
        problems.append(f"the Stalker circled no one: {decided['stalker_state']}")
        return problems
    if not any(hurt_raiders(report) for report in reports["host"]):
        problems.append("the Stalker struck no one, or the debug view does not show it")
    if math.dist(decided["stalker"], STALKER_AT) < 50:
        problems.append("the Stalker did not leave its starting spot for the Raider it noticed")
    if any("exposed" in report["stalker_rules"] for report in circling if report["since_complete"] > REACHES_DARKNESS_WITHIN):
        problems.append("the Stalker went into the Light while circling")

    for part in PARTS:
        if part in ("host", "leaver"):
            continue
        # It never stands still for long. The last report may be from after the host's last, and another one from
        # where it turned back between two of the host's.
        if not any(is_on_the_way(seen, reports["host"][-10:]) for seen in reports[part][-4:-1]):
            problems.append(f"{part} saw the Stalker elsewhere than the host decided")
        heard = [report for report in reports[part] if report["stalker_heard_at"]]
        if not heard or math.dist(heard[-1]["stalker_heard_at"], heard[-1]["stalker"]) > HEARD_WITHIN:
            problems.append(f"{part} did not hear the Stalker circle from where it is")
        growls = reports[part][-1]["growls"]
        if not growls or max(growls) > HEARD_WITHIN:
            problems.append(f"{part} did not hear the Stalker growl from where it is, but this far off: {growls}")
    return problems


def problems_with_interrupted(reports):
    """Steady Light stops its wind-up, and then no one may go on hearing it growl."""
    problems = []
    if reports["host"][-1]["interrupted_state"] != "retreating":
        problems.append(f"Light did not stop a Stalker as it wound up: {reports['host'][-1]['interrupted_state']}")
        return problems
    for part in PARTS:
        if part == "leaver":
            continue
        seen = reports[part][-1]
        if not seen["interrupted_growled"]:
            problems.append(f"{part} did not hear the growl of the Stalker that Light stopped as it wound up")
        if seen["interrupted_growled_to_the_end"]:
            problems.append(f"{part} heard the Stalker growl on after Light had stopped its wind-up")
    return problems


def hurt_raiders(report):
    """The names of the Raiders whose health the host's debug view shows as less than full."""
    return [name for name, rules in report["raider_rules"].items()
            if not any(re.fullmatch(r"health 1[.,]00", line) for line in rules)]


def problems_with_health(reports, ids):
    """The host tells a Raider's health to the player who owns it and to no one else."""
    problems = []
    hurt = {name for report in reports["host"] for name in hurt_raiders(report)}
    for part in PARTS:
        own = ids[part]
        told = {name: max(report["health_messages"].get(name, 0) for report in reports[part]) for name in ids.values()}
        for name, count in told.items():
            if name != own and count:
                problems.append(f"{part} was told the health of {name} {count} times, but it is not theirs")
        if own in hurt and not told[own]:
            problems.append(f"{part} was never told how hurt their own Raider is")
    return problems


def is_on_the_way(seen, decided):
    """Whether the Stalker was seen somewhere between two spots the host reported, facing as it did there."""
    for before, after in zip(decided, decided[1:]):
        (from_x, from_y), (to_x, to_y), (x, y) = before["stalker"], after["stalker"], seen["stalker"]
        length = math.dist(before["stalker"], after["stalker"])
        along = ((x - from_x) * (to_x - from_x) + (y - from_y) * (to_y - from_y)) / length ** 2 if length else 0
        along = min(max(along, 0), 1)
        off_the_way = math.dist((x, y), (from_x + along * (to_x - from_x), from_y + along * (to_y - from_y)))
        turned = turn_between(before["stalker_aim"], after["stalker_aim"])
        off_aim = turn_between(before["stalker_aim"] + along * turned, seen["stalker_aim"])
        if off_the_way <= 5 and abs(off_aim) <= 0.05:
            return True
    return False


def turn_between(from_aim, to_aim):
    return math.remainder(to_aim - from_aim, math.tau)


def problems_with_victim(reports):
    """Three direct Shots kill a Stalker for everyone, a late joiner included, and it stays dead."""
    problems = []
    decided = reports["host"][-1]
    if decided["victim_health"] != 0 or decided["victim_state"] != "dead":
        problems.append(f"the Shots did not kill the Stalker in their way: {decided['victim_health']} health left")
        return problems
    health = [report["victim_health"] for report in reports["host"]]
    if health != sorted(health, reverse=True):
        problems.append("the health of the Stalker in the way of the Shots went up")
    if decided["victim_layer"] != 0:
        problems.append("the dead Stalker can still be hit")

    for part in [*PARTS, LATECOMER]:
        if part in ("host", "leaver") or not reports[part]:
            continue
        seen = reports[part][-1]
        if seen["victim_health"] != 0:
            problems.append(f"{part} still sees the Stalker alive: {seen['victim_health']} health left")
        elif seen["victim_layer"] != 0:
            problems.append(f"{part} can still hit the dead Stalker: collision layer {seen['victim_layer']}")
    return problems


def problems_with_burning(reports):
    """Steady Light takes a Stalker's health for everyone, but only a Shot shows as a hit."""
    problems = []
    for part in PARTS:
        if part == "leaver":
            continue
        seen = reports[part][-1]
        if not 0 < seen["burning_health"] < reports[part][0]["burning_health"]:
            problems.append(f"{part} did not see steady Light hurt the Stalker in it: {seen['burning_health']} health left")
        if seen["hits_shown"] != ["Victim"]:
            problems.append(f"{part} saw {seen['hits_shown']} hit, not just the Stalker that Shots hit")
    return problems


def problems_with_listener(reports, shooter):
    """Walls hide everyone from it, so only the Shots can draw it away from where it wanders."""
    problems = []
    before = [report for report in reports if not report["shots"] and report["since_complete"] < 0]
    # Until the host's first physics tick, it has not decided anything yet.
    if any(report["listener_state"] not in ("", "wandering") for report in before):
        problems.append("the Stalker behind the wall knew of someone before any Shot")
    if any(report["listener_heard_at"] for report in before):
        problems.append("the Stalker behind the wall sounded as if it circled someone before any Shot")
    searching = [report for report in reports if report["listener_state"] == "Searching"]
    if not searching:
        problems.append("the Stalker behind the wall did not Sense the Shots")
    # The shooter stands still, and the noise comes from them. Beyond the crate it may see others and lose track of them.
    if any(math.dist(sighting_in(report["listener_rules"]), report["raiders"][shooter]) > 1
           for report in searching if report["listener"][1] > CRATE_TOP):
        problems.append("the debug view does not show the Sighting of the Stalker behind the wall at the shooter")
    furthest = max(math.dist(report["listener"], LISTENER_AT) for report in reports)
    if furthest <= WANDERS_WITHIN:
        problems.append(f"the Stalker behind the wall did not go to the Shots, only {furthest:.0f} px from its spot")
    if not any(report["listener"][1] < CRATE_TOP for report in reports):
        problems.append("the Stalker behind the wall did not find its way around what was moved into it")
    return problems


def sighting_in(rules):
    """Where the debug view says it is, or infinitely far away."""
    prefix = "Sighting at "
    spots = [line.removeprefix(prefix).split(", ") for line in rules if line.startswith(prefix)]
    return [float(number) for number in spots[0]] if spots else [math.inf, math.inf]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--repeat", metavar="N", type=int, default=1,
                        help="play it N times, every other time with few frames per second, to find random failures")
    parser.add_argument("--keep-logs", action="store_true", help="keep the logs of a run that passes too")
    options = parser.parse_args()
    if options.repeat < 1:
        parser.error("--repeat takes 1 or more")

    subprocess.run(["dotnet", "build", "--verbosity", "quiet", "-nologo"], cwd=PROJECT, check=True)
    # A fresh clone has none of the art imported yet, and running the game does not import it.
    subprocess.run([shutil.which("godot"), "--headless", "--path", str(PROJECT), "--import"],
                   capture_output=True, check=True)
    failed = sum(not passes(options.keep_logs, is_slow=run % 2 == 1) for run in range(options.repeat))
    if options.repeat > 1:
        print(f"{failed} of {options.repeat} runs failed")
    return 1 if failed else 0


def passes(keeps_logs, is_slow):
    logs = Path(tempfile.mkdtemp(prefix="raidiance-multiplayer-"))
    players = {}
    try:
        play(logs, players, is_slow)
        problems = problems_in(players)
    except (TimeoutError, RuntimeError) as error:
        problems = [str(error)]
    finally:
        for player in players.values():
            if player.process.poll() is None:
                player.process.kill()
                player.process.wait()

    pace = f" at {SLOW_FRAMES_PER_SECOND} frames per second" if is_slow else ""
    if problems:
        print(f"FAILED{pace}", *problems, f"Logs: {logs}", sep="\n- ", flush=True)
        return False
    print(f"Passed with {len(PARTS)} instances{pace}", flush=True)
    if keeps_logs:
        print(f"Logs: {logs}", flush=True)
    else:
        shutil.rmtree(logs)
    return True


if __name__ == "__main__":
    sys.exit(main())
