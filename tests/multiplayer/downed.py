"""A Raider who carries the portable Light Source is Downed, and one walks and one fires over them.

Strikes come from the script instead of a Stalker, so that they come at the same moment in every run.
"""

import math
import time

from player import Player, before_host_left, wait_until

PROBE = "res://tests/multiplayer/downed_probe.tscn"
TIMEOUT_SECONDS = 45
# In joining order.
HOST, CARRIER, WALKER = PARTS = ["downed_host", "downed_carrier", "downed_walker"]
# Joins once the carrier is Downed, and leaves as soon as it sees that.
LATECOMER = "downed_latecomer"
# In pixels, and the same as in the probe.
CARRIER_AT = (640, 500)
# Whoever is further up than this has walked over the carrier.
BEYOND_CARRIER = CARRIER_AT[1] - 30
STRIKES_TO_BE_DOWNED = 3
LOOKING_DOWN = math.pi / 2
# Godot gives this one to every host.
HOST_ID = "1"


def play(logs, players, is_slow):
    deadline = time.monotonic() + TIMEOUT_SECONDS

    def start(part):
        players[part] = Player(part, logs, is_slow, PROBE, ["--host"] if part == HOST else ["--join", "127.0.0.1"])

    for count, part in enumerate(PARTS, start=1):
        start(part)
        host = players[HOST]
        wait_until(lambda: any(len(report["raiders"]) == count for report in host.reports())
                   or host.process.poll() is not None, f"{part} to appear", deadline)
        if host.process.poll() is not None:
            raise RuntimeError("the host stopped early; is another game using its port?")
    wait_until(lambda: any(raider["downed"] for raider in host.reports()[-1]["raiders"].values()),
               "a Raider to be Downed", deadline)
    start(LATECOMER)
    for player in players.values():
        wait_until(lambda: player.process.poll() is not None, f"{player.part} to stop", deadline)


def problems_in(players):
    problems = [problem for player in players.values() for problem in player.problems_with_errors()]

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    reports = {part: [report for report in before_host_left(player.reports(), HOST_ID) if report["raiders"]]
               for part, player in players.items()}
    if not all(reports.values()):
        return [*problems, f"no reports from {[part for part, seen in reports.items() if not seen]}"]
    ids = {part: seen[0]["me"] for part, seen in reports.items()}
    carrier = ids[CARRIER]

    for part, seen in reports.items():
        last = seen[-1]
        if carrier not in last["raiders"]:
            problems.append(f"{part} does not see the carrier")
            continue
        downed = last["raiders"][carrier]
        expect([name for name, raider in last["raiders"].items() if raider["downed"]] == [carrier],
               f"{part} does not see exactly the carrier Downed")
        expect(downed["pose"] == "downed", f"{part} does not see the carrier lie, but {downed['pose']}")
        expect(downed["layer"] == 0, f"the carrier is still in the way for {part}: collision layer {downed['layer']}")
        expect(math.dist(downed["at"], CARRIER_AT) < 0.5, f"{part} saw the Downed carrier move to {downed['at']}")
        expect(math.dist(last["portable"], CARRIER_AT) < 1,
               f"{part} does not see the portable Light Source where the carrier let go of it: {last['portable']}")
        expect(not last["portable_held"], f"{part} still sees the Downed carrier hold the portable Light Source")
        expect(all(report["portable_shines"] for report in seen), f"{part} saw the portable Light Source go out")
        told = {name: raider["health_messages"] for name, raider in last["raiders"].items() if raider["health_messages"]}
        expect(told == ({carrier: STRIKES_TO_BE_DOWNED} if part == CARRIER else {}),
               f"{part} was told of these Raiders' health this often: {told}")
        reading = [name for name, raider in last["raiders"].items() if raider["reads_downed"]]
        expect(reading == ([carrier] if part == CARRIER else []), f"{part} reads that these are Downed: {reading}")

    decided = reports[HOST][-1]
    expect(any(report["raiders"].get(carrier, {}).get("pose") == "carry" for report in reports[HOST]),
           "the carrier never carried the portable Light Source")
    expect(abs(decided["raiders"][carrier]["aim"] - LOOKING_DOWN) < 0.1, "the Downed carrier cannot look around")
    own = reports[CARRIER][-1]["raiders"][carrier]
    expect(own["prompt"] == "", f"the Downed carrier is prompted to {own['prompt']}")
    expect(any(report["raiders"][ids[WALKER]]["at"][1] < BEYOND_CARRIER for report in reports[HOST]
               if ids[WALKER] in report["raiders"]), "the walker could not walk over the Downed carrier")

    expect(not any(shot.startswith(f"{carrier}/") for shot in decided["shots"]), "the Downed carrier fired")
    fired = [spot for shot, spot in decided["shots"].items() if shot.startswith(f"{ids[HOST]}/")]
    expect(fired, "the host did not fire")
    expect(all(x > CARRIER_AT[0] + 50 for x, _ in fired), f"the Downed carrier stopped a Shot: {fired}")
    return problems
