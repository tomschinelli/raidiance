"""Plays a short scripted session with several real instances of the game, without windows.

Covers what `dotnet test` cannot see: connecting, spawning, blocking, forged input, Shots, switching a Light
Source, a Stalker noticing someone, one Sensing Shots and leaving.
Fails on any wrong outcome and on any error an instance logs.
"""

import json
import math
import os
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
RAIDER_WIDTH = 28
LISTENER_AT = (1000, 640)
# As far as a Stalker wanders from its starting spot, and a bit.
WANDERS_WITHIN = 4 * 32 + 5

ERROR_CONTEXT_LINES = 12


class Player:
    def __init__(self, part, logs):
        self.part = part
        self.log = logs / f"{part}.log"
        options = ["--host"] if part == "host" else ["--join", "127.0.0.1"]
        environment = os.environ | {
            "PROBE_PART": part,
            "PROBE_KEYS": PARTS.get(part, ""),
            "PROBE_PARTY_SIZE": str(len(PARTS)),
        }
        with self.log.open("w") as output:
            self.process = subprocess.Popen(
                [shutil.which("godot"), "--headless", "--path", str(PROJECT), PROBE, "--", *options],
                stdout=output, stderr=subprocess.STDOUT, env=environment)

    def lines(self):
        return self.log.read_text(encoding="utf-8", errors="replace").splitlines()

    def reports(self):
        # The last line may still be half written.
        return [json.loads(line[6:]) for line in self.lines()
                if line.startswith("PROBE ") and line.endswith("}")]


def wait_until(condition, what, deadline):
    while not condition():
        if time.monotonic() > deadline:
            raise TimeoutError(f"gave up waiting for {what}")
        time.sleep(0.05)


def play(logs, players):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    for count, part in enumerate(PARTS, start=1):
        players[part] = Player(part, logs)
        host = players["host"]
        wait_until(
            lambda: any(len(report["raiders"]) == count for report in host.reports())
            or host.process.poll() is not None,
            f"{part} to appear", deadline)
        if host.process.poll() is not None:
            raise RuntimeError("the host stopped early; is another game using its port?")
    wait_until(lambda: any(report["switchable_on"] for report in players["host"].reports()),
               "the host to switch the Light Source on", deadline)
    players[LATECOMER] = Player(LATECOMER, logs)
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
    problems += problems_with_listener(reports["host"])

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
        errors = [index for index, line in enumerate(lines) if "ERROR" in line]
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
    """It must have noticed a Raider, come close to them but not too close, and be in the same place for everyone."""
    problems = []
    decided = reports["host"][-1]
    if not decided["stalker_state"].startswith("noticed "):
        problems.append(f"the Stalker noticed no one: {decided['stalker_state']}")
        return problems
    if math.dist(decided["stalker"], STALKER_AT) < 50:
        problems.append("the Stalker did not come to the Raider it noticed")
    away = min(math.dist(decided["stalker"], raider) for raider in decided["raiders"].values()) / RAIDER_WIDTH
    if not 2 <= away <= 5:
        problems.append(f"the Stalker should be a few Raider widths away, but is {away:.1f}")

    for part in PARTS:
        if part in ("host", "leaver"):
            continue
        seen = reports[part][-1]
        if math.dist(seen["stalker"], decided["stalker"]) > 1 or abs(seen["stalker_aim"] - decided["stalker_aim"]) > 0.01:
            problems.append(f"{part} saw the Stalker elsewhere than the host decided")
    return problems


def problems_with_listener(reports):
    """Walls hide everyone from it, so only the Shots can draw it away from where it wanders."""
    problems = []
    before = [report for report in reports if not report["shots"] and report["since_complete"] < 0]
    # Until the host's first physics tick, it has not decided anything yet.
    if any(report["listener_state"] not in ("", "wandering") for report in before):
        problems.append("the Stalker behind the wall knew of someone before any Shot")
    if not any(report["listener_state"] == "going to a Sighting" for report in reports):
        problems.append("the Stalker behind the wall did not Sense the Shots")
    furthest = max(math.dist(report["listener"], LISTENER_AT) for report in reports)
    if furthest <= WANDERS_WITHIN:
        problems.append(f"the Stalker behind the wall did not go to the Shots, only {furthest:.0f} px from its spot")
    return problems


def main():
    subprocess.run(["dotnet", "build", "--verbosity", "quiet", "-nologo"], cwd=PROJECT, check=True)
    # A fresh clone has none of the art imported yet, and running the game does not import it.
    subprocess.run([shutil.which("godot"), "--headless", "--path", str(PROJECT), "--import"],
                   capture_output=True, check=True)
    logs = Path(tempfile.mkdtemp(prefix="raidiance-multiplayer-"))
    players = {}
    try:
        play(logs, players)
        problems = problems_in(players)
    except (TimeoutError, RuntimeError) as error:
        problems = [str(error)]
    finally:
        for player in players.values():
            if player.process.poll() is None:
                player.process.kill()
                player.process.wait()

    if problems:
        print("FAILED", *problems, f"Logs: {logs}", sep="\n- ")
        return 1
    shutil.rmtree(logs)
    print(f"Passed with {len(PARTS)} instances")
    return 0


if __name__ == "__main__":
    sys.exit(main())
