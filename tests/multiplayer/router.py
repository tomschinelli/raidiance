"""A Host lets the game open the router and runs the Port Check, against a fake router and never the real one. After
a Raid, the Lobby must still know about the router."""

import time

from player import Player, wait_until

PROBE = "res://tests/multiplayer/router_probe.tscn"
TIMEOUT_SECONDS = 45
HOST = "router_host"
INTERNET_ADDRESS = "198.51.100.7"
# SAID and CALLS follow Visits in RouterProbe.cs, so change them together.
# What the Lobby must say in each visit, in this order, and whether it shows the internet address with it.
SAID = [
    [("Checking", True), ("Confirmed", True)],
    [("Checking", True), ("Could not confirm", True)],
    [("Checking", True)],
    [("will not help", False)],
    # The first Raid interrupts the Port Check, so it runs again after that Raid. After the second, its result still counts.
    [("Checking", True), ("Checking", True), ("Confirmed", True), ("Confirmed", True)],
]
# The router refuses to open the port in the fourth visit, so there is nothing to close. The last close is at quitting.
CALLS = ["open", "close", "open", "close", "open", "close", "open", "open", "close"]


def play(logs, players, is_slow, port):
    own_folder = logs / f"{HOST}-files"
    own_folder.mkdir()
    # Where Godot remembers the name, on Windows and on Linux: not that of whoever runs this.
    players[HOST] = Player(HOST, logs, is_slow, port, PROBE,
                           environment={"APPDATA": str(own_folder), "XDG_DATA_HOME": str(own_folder)})
    wait_until(lambda: players[HOST].process.poll() is not None, f"{HOST} to stop", time.monotonic() + TIMEOUT_SECONDS)


def problems_in(players):
    host = players[HOST]
    problems = host.problems_with_errors()
    reports = host.reports()

    for visit, wanted in enumerate(SAID):
        lobby = [report for report in reports if report["visit"] == visit and report["screen"] == "Lobby"]
        seen = [(report["status"], report["internet_address"]) for report in lobby
                if report["status"] and not report["status"].startswith("Asking")]
        fits = len(seen) == len(wanted) and all(
            text in status and address == (INTERNET_ADDRESS if has_address else "")
            for (status, address), (text, has_address) in zip(seen, wanted))
        if not fits:
            problems.append(f"in visit {visit + 1} the Lobby did not say {wanted}, but {seen}")
        if any(len(report["names"]) != 1 for report in lobby):
            problems.append(f"in visit {visit + 1} the Port Check showed up in the Party")
        if [report["asked"] for report in lobby].count(True) != 1:
            problems.append(f"in visit {visit + 1} the Lobby did not ask about the router exactly once")

    raids = [report["party_size"] for report in reports if report["screen"] == "Game"]
    if raids != [1, 1]:
        problems.append(f"two Raids did not start with the Host alone, the first while the Port Check ran: {raids}")

    wanted = [f"ROUTER {call} {host.port} {moment}" for call in CALLS for moment in ("begins", "ends")]
    calls = [line for line in host.lines() if line.startswith("ROUTER ")]
    if calls != wanted:
        problems.append(f"the router was not called one after the other, or not closed: {calls}")
    return problems
