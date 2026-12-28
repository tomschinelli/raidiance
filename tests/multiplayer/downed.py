"""A Raider who carries the portable Light Source is Downed, and one walks over them. Then one stands right on them and
revives them, after pressing E again without a pause, letting go, being hurt and only tapping E, once each. Both walk
off, and the revived one revives the other, who leaves the game during it. Then the host is Downed, and the last standing
Raider leaves, which wipes out the Party.

Strikes come from the script instead of a Stalker, so that they come at the same moment in every run.
"""

import math
import time

from player import Player, before_host_left, wait_until

PROBE = "res://tests/multiplayer/downed_probe.tscn"
TIMEOUT_SECONDS = 60
# In joining order.
HOST, CARRIER, WALKER = PARTS = ["downed_host", "downed_carrier", "downed_walker"]
# Joins once the carrier is Downed, and leaves as soon as it sees that.
LATECOMER = "downed_latecomer"
# The same as in the probe. The others have no name, so the Party List calls them "Raider".
NAMES = {CARRIER: "Carrier", WALKER: "Walker"}
WIPED_OUT = "Party wiped out"
# In pixels, and the same as in the probe.
CARRIER_AT = (640, 500)
# Whoever is further up than this has walked over the carrier.
BEYOND_CARRIER = CARRIER_AT[1] - 30
# As a share. The probe holds E for less than a third of the time before it lets go, and before it is hurt.
CANCELLED_BEFORE = 0.6
# Whoever is this far from where both stood is not stuck there.
WALKED_OFF = 28
LOOKING_DOWN = math.pi / 2
# What the upper body shows while a Raider stands and walks with nothing else to do.
WITH_A_SWORD = {"hold", "walk"}
# Godot gives this one to every host.
HOST_ID = "1"


def play(logs, players, is_slow, port):
    deadline = time.monotonic() + TIMEOUT_SECONDS

    def start(part):
        players[part] = Player(part, logs, is_slow, port, PROBE, ["--host"] if part == HOST else ["--join", "127.0.0.1"])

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
    everything = reports
    reports = {part: before_reviving(seen) for part, seen in everything.items()}
    if not all(reports.values()):
        return [*problems, "someone was revived before anyone was Downed"]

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
    for part in PARTS:
        poses = {report["raiders"][ids[WALKER]]["pose"] for report in reports[part] if ids[WALKER] in report["raiders"]}
        expect({"hold", "walk"} <= poses, f"{part} does not see the walker stand and walk, but {sorted(poses)}")

    return (problems + problems_with_swords(everything) + problems_with_reviving(everything, ids)
            + problems_with_wiping_out(everything) + problems_with_party_list(everything))


def problems_with_swords(reports):
    """Everyone sees a Sword on every Raider, but not while they carry something, revive someone or are Downed."""
    wrong = {f"{part} sees {'a' if raider['shows_sword'] else 'no'} Sword on a Raider in the pose {raider['pose']}"
             for part, seen in reports.items() for report in seen for raider in report["raiders"].values()
             if raider["shows_sword"] != (raider["pose"] in WITH_A_SWORD)}
    return sorted(wrong)


def problems_with_party_list(reports):
    problems = []
    names = {seen[0]["me"]: NAMES[part] for part, seen in reports.items() if part in NAMES}

    def others(report):
        return sorted(names.get(name, "Raider") + (" (Downed)" if raider["downed"] else "")
                      for name, raider in report["raiders"].items() if name != report["me"])

    for part, seen in reports.items():
        # A Raider can be there before their name is, so from when the whole Party is on the list with their names.
        since = next((index for index, report in enumerate(seen)
                      if len(report["raiders"]) >= len(PARTS) and report["party_list"] == others(report)), None)
        if since is None:
            problems.append(f"{part} never read the names of the Party, but {seen[-1]['party_list']}")
            continue
        for report in seen[since:]:
            if report["party_list"] != others(report):
                problems.append(f"{part} reads {report['party_list']} on the Party List, not {others(report)}")
                break

    lists = [report["party_list"] for report in reports[HOST]]
    if not any(len(rows) == len(PARTS) - 1 for rows in lists) or lists[-1]:
        problems.append(f"the host's Party List did not fill and then empty as the others left, but ends as {lists[-1]}")
    return problems


def problems_with_wiping_out(reports):
    problems = []

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    for part, seen in reports.items():
        if part != HOST:
            expect(not any(report["result"] for report in seen), f"{part} saw the Raid end while they were in it")

    host = reports[HOST]
    alone = [report for report in host if list(report["raiders"]) == [HOST_ID] and report["raiders"][HOST_ID]["downed"]]
    expect(any(report["raiders"][HOST_ID]["downed"] and len(report["raiders"]) == 2 and not report["result"]
               for report in host), "the Raid did not go on with the host Downed while the carrier stood")
    expect(alone and alone[-1]["result"] == WIPED_OUT,
           "the Party was not wiped out when the last standing Raider left")
    expect(all(report in alone for report in host if report["result"]), "the Raid ended before the last one had left")
    return problems


def before_reviving(seen):
    return seen[:next((index for index, report in enumerate(seen) if anyone_revives(report)), len(seen))]


def anyone_revives(report):
    return any(raider["revives"] for raider in report["raiders"].values())


def attempts_of(seen, reviver):
    """Each run of reports in a row in which this Raider revives someone, without losing progress."""
    attempts = [[]]
    for report in seen:
        raider = report["raiders"].get(reviver, {})
        if not raider.get("revives"):
            attempts.append([])
            continue
        if attempts[-1] and raider["progress"] < attempts[-1][-1]["raiders"][reviver]["progress"]:
            attempts.append([])
        attempts[-1].append(report)
    return [attempt for attempt in attempts if attempt]


def problems_with_reviving(reports, ids):
    problems = []

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    carrier, walker = ids[CARRIER], ids[WALKER]
    for part in PARTS:
        attempts = attempts_of(reports[part], walker)
        if len(attempts) != 4:
            problems.append(f"{part} saw the walker revive {len(attempts)} times instead of 4")
            continue
        ends = [attempt[-1]["raiders"][walker]["progress"] for attempt in attempts]
        starts = [attempt[0]["raiders"][walker]["progress"] for attempt in attempts]
        expect(max(ends[:3]) < CANCELLED_BEFORE, f"{part} saw a cancelled revive get as far as {ends}")
        expect(max(starts) < 0.25, f"{part} saw a revive start with progress left: {starts}")
        expect(ends[3] > 0.8, f"{part} saw the last revive end at {ends[3]}")
        during = [report["raiders"] for attempt in attempts for report in attempt]
        expect(all(raiders[walker]["pose"] == "revive" for raiders in during), f"{part} does not see the walker revive")
        expect(all(math.dist(raiders[walker]["at"], CARRIER_AT) < 1 for raiders in during),
               f"{part} saw the walker move while reviving")

        for report in reports[part]:
            raiders = report["raiders"]
            at_prompt = [name for name, raider in raiders.items() if raider["ring_at_prompt"]]
            in_middle = [name for name, raider in raiders.items() if raider["ring_in_middle"]]
            own = raiders.get(report["me"], {})
            revives = own.get("revives")
            is_revived = own.get("downed") and any(raider["revives"] == report["me"] for raider in raiders.values())
            if (at_prompt, in_middle) != ([report["me"]] if revives else [], [report["me"]] if is_revived else []):
                problems.append(f"{part} sees a wrong ring: {at_prompt} at the prompt and {in_middle} in the middle, "
                                f"of {raiders}")
                break
            if revives and own["prompt"] != "Revive":
                problems.append(f"{part} is prompted to {own['prompt']} while reviving")
                break

        stood = [report["raiders"] for report in reports[part][reports[part].index(attempts[3][-1]) + 1:]
                 if walker in report["raiders"] and not report["raiders"][walker]["downed"]]
        if not stood:
            problems.append(f"{part} did not see what came after the revive")
            continue
        expect(not stood[-1][carrier]["downed"] and stood[-1][carrier]["layer"] != 0,
               f"{part} does not see the revived carrier stand")
        expect(stood[-1][carrier]["at"][0] > CARRIER_AT[0] + WALKED_OFF,
               f"the revived carrier is stuck at {stood[-1][carrier]['at']} for {part}")
        expect(stood[-1][walker]["at"][1] < CARRIER_AT[1] - WALKED_OFF,
               f"the walker is stuck on the revived carrier at {stood[-1][walker]['at']} for {part}")

    expect(all(attempt[0]["holds_use"] for attempt in attempts_of(reports[WALKER], walker)),
           "the walker began to revive without holding E")
    for part in (HOST, CARRIER):
        # The carrier leaves too, later on.
        last = [report["raiders"] for report in reports[part] if carrier in report["raiders"]][-1]
        expect(len(attempts_of(reports[part], carrier)) == 1, f"{part} did not see the carrier revive the walker once")
        expect(walker not in last, f"{part} still sees the walker, who left while being revived")
        expect(not last[carrier]["revives"], f"{part} still sees the carrier revive the walker, who left")
    return problems
