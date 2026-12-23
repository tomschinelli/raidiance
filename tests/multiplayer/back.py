"""The host brings the Party back to the Lobby. First from a Raid started with launch options. Then from the menu: they go
back in the middle of a fight, someone new joins in the Lobby, and they play on. After that, the host ends Raids and
starts the next ones in the same moment, while one player stands still, and while another closes the game.
"""

import time

from player import start_from_menu, wait_until

PROBE = "res://tests/multiplayer/back_probe.tscn"
GIVE_UP_AFTER_SECONDS = 55
TIMEOUT_SECONDS = 60
ENDED = "The host ended the Raid"
# In joining order. They type these names into the menu.
PARTS = {"host": "Anna", "fighter": "Ben", "slow": "Cleo"}
NEWCOMER = ("newcomer", "Dora")
LAUNCHED = {"launched_host": ["--host"], "launched_guest": ["--join", "127.0.0.1"]}


def play(logs, players, is_slow):
    deadline = time.monotonic() + TIMEOUT_SECONDS

    def start(part, options=()):
        players[part] = start_from_menu("back", part, logs, is_slow, PROBE, GIVE_UP_AFTER_SECONDS, options)

    def host_reports(host, what):
        wait_until(lambda: any(report["what"] == what for report in players[host].reports())
                   or players[host].process.poll() is not None, f"back_{host} to report \"{what}\"", deadline)
        if players[host].process.poll() is not None:
            raise RuntimeError(f"back_{host} stopped early; is another game using its port?")

    def everyone_stops():
        for player in players.values():
            wait_until(lambda: player.process.poll() is not None, f"{player.part} to stop", deadline)

    for part, options in LAUNCHED.items():
        start(part, options)
        if part == "launched_host":
            host_reports(part, "hosting")
    everyone_stops()

    for count, part in enumerate(PARTS, start=1):
        start(part)
        host_reports("host", f"lobby 1 of {count}")
    host_reports("host", "back")
    start(NEWCOMER[0])
    everyone_stops()


def problems_in(players):
    problems = []

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    for player in players.values():
        problems += player.problems_with_errors()
    seen = {part: {report["what"]: report for report in player.reports()} for part, player in players.items()}
    for part, reports in seen.items():
        expect("gave up" not in reports, f"back_{part} gave up, on the screen {reports.get('gave up', {}).get('screen')}")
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
    expect(not seen["fighter"]["menu"]["has_back"], "someone other than the host can end the Raid")

    host = seen["host"]
    first, second = (host[f"start of raid {number}"] for number in (1, 2))
    moved = host["end of raid 1"]
    expect(moved["raiders"] != first["raiders"], "nobody moved in the first Raid, so it shows nothing about the second")
    expect(second["raiders"][:len(PARTS)] == first["raiders"], "the Raiders did not start the second Raid like the first")
    expect(second["stalkers"] == first["stalkers"], "the Stalkers did not start the second Raid like the first")
    return problems
