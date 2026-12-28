"""The host brings the Party back to the Lobby. First from a Raid started with launch options. Then from the menu: they go
back while two of them walk, someone new joins in the Lobby, and they play on. After that, the host ends Raids and starts
the next ones in the same moment, while one player stands still, and while another closes the game.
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

PROBE = "res://tests/multiplayer/back_probe.tscn"
GIVE_UP_AFTER_SECONDS = 55
TIMEOUT_SECONDS = 60
ENDED = "The host ended the Raid"
# In joining order. They type these names into the menu.
PARTS = {"host": "Anna", "walker": "Ben", "slow": "Cleo"}
NEWCOMER = ("newcomer", "Dora")
LAUNCHED = {"launched_host": ["--host"], "launched_guest": ["--join", "127.0.0.1"]}


def play(logs, players, is_slow, port):
    deadline = time.monotonic() + TIMEOUT_SECONDS

    def start(part, options=()):
        return start_from_menu("back", part, logs, is_slow, port, PROBE, GIVE_UP_AFTER_SECONDS, options)

    for part, options in LAUNCHED.items():
        players[part] = start(part, options)
        if part == "launched_host":
            wait_for_report(players[part], "hosting", deadline)
    wait_until_all_stop(players, deadline)

    gather_in_lobby(start, PARTS, players, deadline)
    wait_for_report(players["host"], "back", deadline)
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

    for part in LAUNCHED:
        back = seen[part]["back"]
        expect(len(back["names"]) == 2 and back["message"] == ENDED,
               f"{part} did not come back to the Lobby with the Party: {back}")
        expect(seen[part]["next raid"]["party_size"] == 2, f"{part} did not start the next Raid with both")
    expect(seen["launched_guest"]["host left"]["message"] == "The host left",
           "whoever joined with a launch option was not told in the menu that the host left")

    names = list(PARTS.values())
    for part in PARTS:
        back = seen[part]["back"]
        expect(back["names"] == names, f"{part} does not see the Party in the Lobby: {back['names']}")
        expect(back["message"] == ENDED, f"{part} was not told that the host ended the Raid: {back['message']!r}")
        expect(back["may_start"] == (part == "host"), f"{part} has the wrong buttons in the Lobby")
        expect(back["pointer"], f"{part} has no mouse pointer in the Lobby")
    for part in [*PARTS, NEWCOMER[0]]:
        joined = seen[part]["someone new"]["names"]
        expect(joined == [*names, NEWCOMER[1]], f"{part} does not see who joined in the Lobby: {joined}")
        second = seen[part]["second raid"]["party_size"]
        expect(second == 4, f"{part} had a Party of {second} in the second Raid, not 4")
        if part != NEWCOMER[0]:
            last = seen[part]["last raid"]
            expect(last["screens"] == 1, f"{part} still has something of an earlier Raid")
    expect(not seen["walker"]["menu"]["has_back"], "someone other than the host can end the Raid")

    host = seen["host"]
    expect(host["late news"]["downed"] and not host["late news"]["shows"],
           f"news about the old Raid shows over the Lobby: {host['late news']}")
    waiting = host["waiting for slow"]
    expect(waiting["says"] == "Waiting for a player, then the Raid starts" and not waiting["may_start"],
           f"the Lobby did not show the host that it waits for the slow player: {waiting}")
    first, second = (host[f"start of raid {number}"] for number in (1, 2))
    moved = host["end of raid 1"]
    expect(moved["raiders"] != first["raiders"], "nobody moved in the first Raid, so it shows nothing about the second")
    expect(second["raiders"][:len(PARTS)] == first["raiders"], "the Raiders did not start the second Raid like the first")
    expect(second["stalkers"] == first["stalkers"], "the Stalkers did not start the second Raid like the first")
    return problems
