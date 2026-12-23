"""Connections that end without anyone choosing Leave. In a first Raid, two close their game in the same moment, then one
loses the connection, and then the host does. Whoever is left plays a second Raid, whose host closes the game, and then
a third one without them.

A lost connection is a game that stands still: nothing comes from it any more, and it says no goodbye. When it goes on,
it finds that nobody answers it either, just as after a cut cable.
"""

import time

from player import start_from_menu, wait_until

PROBE = "res://tests/multiplayer/lost_probe.tscn"
GIVE_UP_AFTER_SECONDS = 85
TIMEOUT_SECONDS = 90
# In joining order.
PARTS = ["host", "quitter", "other_quitter", "cut", "stayer"]
# The ticket says about 10, and noticing it takes a slow instance a moment.
MOST_SECONDS_UNTIL_LOST = 11


def play(logs, players, is_slow):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    for count, part in enumerate(PARTS, start=1):
        players[part] = start_from_menu("lost", part, logs, is_slow, PROBE, GIVE_UP_AFTER_SECONDS)
        host = players["host"]
        wait_until(lambda: any(report["what"] == f"lobby 1 of {count}" for report in host.reports())
                   or host.process.poll() is not None, f"lost_{part} to appear in the Lobby", deadline)
        if host.process.poll() is not None:
            raise RuntimeError("the host stopped early; is another game using its port?")
    for player in players.values():
        wait_until(lambda: player.process.poll() is not None, f"{player.part} to stop", deadline)


def problems_in(players):
    problems = []

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    for player in players.values():
        problems += player.problems_with_errors()
    seen = {part: {report["what"]: report for report in player.reports()} for part, player in players.items()}
    for part, reports in seen.items():
        expect("gave up" not in reports, f"lost_{part} gave up, on the screen {reports.get('gave up', {}).get('screen')}")
    if problems:
        return problems

    host, cut, stayer = seen["host"], seen["cut"], seen["stayer"]
    for part, noticed in (("host", host["cut gone"]), ("stayer", stayer["cut gone"]), ("stayer", stayer["host gone"])):
        expect(noticed["after"] <= MOST_SECONDS_UNTIL_LOST,
               f"for the {part}, it took {noticed['after']:.1f} seconds until \"{noticed['what']}\"")
    for part, lost in (("cut", cut["lost"]), ("stayer", stayer["host gone"])):
        expect(lost["message"] == "Connection lost", f"the {part} was not told that the connection is lost: {lost['message']}")
    for part in (cut, stayer):
        expect(part["host closed"]["message"] == "The host left",
               f"closing the host's game did not say that the host left: {part['host closed']['message']}")
        expect("third raid" in part, "hosting and joining did not work again after the host closed the game")
    return problems
