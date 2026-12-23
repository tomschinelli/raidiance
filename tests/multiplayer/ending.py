"""Raids end with a result, and everyone goes back to the Lobby. First a Raid started with launch options: the Party is
wiped out, and two others with a launch option come too late, one of them already allowed to join. Back
in the Lobby, two more join with a launch option, and the host starts the next Raid the moment the second one is let in.
Then from the menu:
the Party wins with one Raider Downed, nobody can be hurt or join while the result shows, and someone new joins in the
Lobby, with the name of another. In the second Raid, everyone reads the others on the Party List. Then a win and a wipe
come in the same tick while one player stands still, and the host does not wait but starts the third Raid at once. That
one must not end by itself. A wipe ends it, a win after that changes
nothing, and the host leaves while the result shows.

Strikes and wins come from the script, so that they come at the same moment in every run.
"""

import time

from player import (
    gather_in_lobby,
    problems_on_the_way,
    reports_by_what,
    start_from_menu,
    wait_for_report,
    wait_until_all_stop,
)

PROBE = "res://tests/multiplayer/ending_probe.tscn"
GIVE_UP_AFTER_SECONDS = 60
TIMEOUT_SECONDS = 90
WON = "Boss defeated"
WIPED_OUT = "Party wiped out"
STILL_ENDING = "The last Raid is still ending, try again in a moment"
# In joining order. They type these names into the menu.
PARTS = {"host": "Anna", "guest": "Ben", "slow": "Cleo"}
# The same name as one in the Party already.
NEWCOMER = ("newcomer", "Ben")
JOIN = ["--join", "127.0.0.1"]
LAUNCHED = {"launched_host": ["--host"], "launched_guest": JOIN, "launched_straggler": JOIN, "launched_late": JOIN,
            "launched_to_lobby": JOIN, "launched_to_start": JOIN}
TOO_LATE = ("launched_straggler", "launched_late")
# In seconds. The slow runs have 10 frames per second, and the news may take a few of them.
RESULT_SHOWS = (4, 6.5)


def play(logs, players, is_slow):
    deadline = time.monotonic() + TIMEOUT_SECONDS

    def start(part, options=()):
        return start_from_menu("ending", part, logs, is_slow, PROBE, GIVE_UP_AFTER_SECONDS, options)

    for part, options in LAUNCHED.items():
        players[part] = start(part, options)
        if part == "launched_host":
            wait_for_report(players[part], "hosting", deadline)
    wait_until_all_stop(players, deadline)

    gather_in_lobby(start, PARTS, players, deadline)
    players[NEWCOMER[0]] = start(NEWCOMER[0])
    wait_until_all_stop(players, deadline)


def problems_in(players):
    problems = []

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    seen = reports_by_what(players)
    problems += problems_on_the_way(players, seen)
    if problems:
        return problems

    def expect_end(part, what, words, names):
        end, back = seen[part][what], seen[part]["back"]
        expect(end["result"] == words, f"{part} read {end['result']!r} over the Level, not {words!r}")
        expect(RESULT_SHOWS[0] <= end["seconds"] <= RESULT_SHOWS[1],
               f"{part} saw the result for {end['seconds']} seconds")
        expect(back["message"] == words, f"{part} reads {back['message']!r} in the Lobby, not {words!r}")
        expect(len(back["names"]) == names, f"{part} is not back in the Lobby with the Party: {back['names']}")

    for part in ("launched_host", "launched_guest"):
        expect_end(part, "wipe", WIPED_OUT, names=2)
    expect(seen["launched_host"]["most raiders"]["count"] == 2, "someone got into a Raid that had a result")
    for part in TOO_LATE:
        expect(STILL_ENDING in players[part].lines(), f"{part} was not told that the Raid is ending")

    in_lobby = seen["launched_to_lobby"]["back"]
    expect(in_lobby["message"] == "" and not in_lobby["may_start"] and in_lobby["pointer"],
           f"whoever joined the Lobby with a launch option does not see it as from the menu: {in_lobby}")
    in_next = {part: seen[part]["next raid"] for part in LAUNCHED if part not in TOO_LATE}
    for part, state in in_next.items():
        expect(state["result"] == "" and state["standing"] == 4 and state["screens"] == 1,
               f"{part} did not start the next Raid afresh: {state}")
        if part != "launched_host":
            message = seen[part]["host left"]["message"]
            expect(message == "The host left", f"{part} read {message!r} in the menu after the host left")

    for part in PARTS:
        expect_end(part, "win", WON, names=len(PARTS))
    host = seen["host"]
    expect(host["one downed"]["result"] == "", "the Raid ended while others still stood")
    after = host["after the win"]
    expect(after["walked"] > 20, f"a standing Raider could not walk after the win, only {after['walked']:.0f} px")
    expect(not after["downed"] and after["health"] == 1, f"a Raider was hurt after the win: {after}")
    expect(after["stalker_unhurt"], "a Stalker was hurt after the win")
    refused = seen[NEWCOMER[0]]["refused"]["message"]
    expect(refused == STILL_ENDING, f"whoever joined while the result showed was told {refused!r}")

    full_health = host["fresh 1"]["stalker_health"]
    for part in [*PARTS, NEWCOMER[0]]:
        for number in (2, 3):
            if part == "host" and number == 3:
                continue
            fresh = seen[part][f"fresh {number}"]
            expect(fresh == {"what": f"fresh {number}", "result": "", "standing": 4, "health": 1,
                             "stalker_health": full_health, "screens": 1},
                   f"{part} did not start raid {number} afresh: {fresh}")
    first, second = (host[f"start of raid {number}"] for number in (1, 2))
    expect(second["raiders"][:len(PARTS)] == first["raiders"], "the Raiders did not start the second Raid like the first")

    everyone = [*PARTS, NEWCOMER[0]]
    own = {part: seen[part]["party list"]["own"] for part in everyone}
    expect(len({colour for _, colour in own.values()}) == len(everyone), f"two Raiders wear one colour: {own}")
    for part in everyone:
        rows = seen[part]["party list"]["rows"]
        others = sorted(own[other] for other in everyone if other != part)
        expect(rows == others, f"{part} reads {rows} on the Party List, not {others}")

    both = host["win and wipe"]
    expect(both["result"] == WON and both["standing"] == 0, f"a win and a wipe in one tick were not a win: {both}")
    expect(host["left early"]["message"] == WON,
           f"the Lobby does not show the result after Back to lobby, but {host['left early']['message']!r}")
    goes_on = host["raid goes on"]
    expect(goes_on["is_same"] and goes_on["result"] == "", f"the last Raid ended the next one: {goes_on}")
    expect(host["win after wipe"]["result"] == WIPED_OUT, "a win after a wipe changed the result")
    for part in ("guest", "slow", NEWCOMER[0]):
        expect(seen[part]["last result"]["result"] == WIPED_OUT, f"{part} did not see the wipe in the third Raid")
        expect(seen[part]["host left"]["message"] == "The host left",
               f"{part} was not told that the host left while the result showed")
    return problems
