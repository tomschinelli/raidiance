"""Connections that end without anyone choosing Leave. In a first Raid, two close their game in the same moment, then one
loses the connection, and then the host does. Whoever is left plays a second Raid, whose host closes the game, and then
a third one without them.

The one who loses the connection first walks and attacks at that moment, and their Raider must not go on for long.

A lost connection is a game that stands still: nothing comes from it any more, and it says no goodbye. When it goes on,
it finds that nobody answers it either, just as after a cut cable.
"""

import time

from player import (
    gather_in_lobby,
    problems_on_the_way,
    reports_by_what,
    start_from_menu,
    wait_until_all_stop,
)

PROBE = "res://tests/multiplayer/lost_probe.tscn"
GIVE_UP_AFTER_SECONDS = 85
TIMEOUT_SECONDS = 90
# In joining order.
PARTS = ["host", "quitter", "other_quitter", "cut", "stayer"]
# The ticket says about 10, and noticing it takes a slow instance a moment.
MOST_SECONDS_UNTIL_LOST = 11


def play(logs, players, is_slow):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    gather_in_lobby(lambda part: start_from_menu("lost", part, logs, is_slow, PROBE, GIVE_UP_AFTER_SECONDS),
                    PARTS, players, deadline)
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

    host, cut, stayer = seen["host"], seen["cut"], seen["stayer"]
    for part, noticed in (("host", host["cut gone"]), ("stayer", stayer["cut gone"]), ("stayer", stayer["host gone"])):
        expect(noticed["after"] <= MOST_SECONDS_UNTIL_LOST,
               f"for the {part}, it took {noticed['after']:.1f} seconds until \"{noticed['what']}\"")
    lost_raider = host["lost raider"]
    expect(lost_raider["walked_before"] > 5, "the lost Raider never walked, so it shows nothing about stopping")
    expect(lost_raider["walked"] < 0.5, f"the lost Raider walked on for {lost_raider['walked']:.0f} px")
    expect(lost_raider["attacks"] == 0, f"the lost Raider attacked {lost_raider['attacks']} more times")
    for part, lost in (("cut", cut["lost"]), ("stayer", stayer["host gone"])):
        expect(lost["message"] == "Connection lost", f"the {part} was not told that the connection is lost: {lost['message']}")
    for part in (cut, stayer):
        expect(part["host closed"]["message"] == "The host left",
               f"closing the host's game did not say that the host left: {part['host closed']['message']}")
        expect("third raid" in part, "hosting and joining did not work again after the host closed the game")
    return problems
