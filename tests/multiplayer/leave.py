"""Leaving through the Esc menu. First one leaves a Raid started with a launch option. Then three play a Raid from the
menu: a guest tries the menu and leaves, the host leaves, and they all play a second Raid without restarting."""

import time

from player import (
    gather_in_lobby,
    problems_on_the_way,
    reports_by_what,
    start_from_menu,
    wait_until,
    wait_until_all_stop,
)

PROBE = "res://tests/multiplayer/leave_probe.tscn"
GIVE_UP_AFTER_SECONDS = 40
TIMEOUT_SECONDS = 45
# In joining order.
PARTS = ["host", "guest", "stayer"]


def start(part, logs, is_slow, options=()):
    return start_from_menu("leave", part, logs, is_slow, PROBE, GIVE_UP_AFTER_SECONDS, options)


def play(logs, players, is_slow):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    # Alone, and gone before the others host, because they need the port.
    players["launched"] = launched = start("launched", logs, is_slow, ["--host"])
    wait_until(lambda: launched.process.poll() is not None, "leave_launched to stop", deadline)
    gather_in_lobby(lambda part: start(part, logs, is_slow), PARTS, players, deadline)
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

    again = seen["launched"].get("hosted again", {})
    expect(again.get("screen") == "Lobby",
           f"after leaving a launched Raid, Host did not open the Lobby: {again.get('screen')}")

    menu, resumed = seen["guest"]["menu"], seen["guest"]["resumed"]
    expect(menu["open"], "Esc did not open the menu")
    expect(not menu["crosshair_while_open"], "the crosshair showed over the menu")
    expect(menu["moved"] < 0.5, f"the Raider moved {menu['moved']:.1f} px while the menu was open")
    expect(menu["attacks"] == 0, "the Raider attacked while the menu was open")
    expect(not menu["open_after_resume"] and menu["crosshair_after_resume"], "Resume did not close the menu")
    expect(menu["attacks_after_resume"] == 0, "clicking Resume made the Raider attack")
    expect(resumed["moved"] > 5 and resumed["attacks"] > 0, "the Raider does not move and attack after Resume")

    host, guest, stayer = seen["host"], seen["guest"], seen["stayer"]
    expect(guest["left"]["message"] == "", f"leaving showed the guest a message: {guest['left']['message']}")
    expect(stayer["guest gone"]["raiders"] == 2, "the Raider who left is still there for the others")
    expect(host["behind the menu"]["moved"] > 5, "the Raid did not go on for those who stayed")
    expect(not host["behind the menu"]["paused"], "the menu paused the game")
    warning = host["warning"]
    expect(warning["shows"] and warning["screen"] == "Game", "the host was not warned before leaving")
    expect(not warning["shows_after_reopening"], "the menu did not start over after the host backed out")
    expect(host["left"]["message"] == "", f"leaving showed the host a message: {host['left']['message']}")
    expect(stayer["host left"]["message"] == "The host left",
           f"the stayer was not told that the host left: {stayer['host left']['message']}")
    expect(guest["refused"]["message"] == "A Raid is running, try again when it is over",
           f"the guest got back into the Raid they had left: {guest['refused']['message']}")
    for part in (host, guest, stayer):
        expect("second raid" in part, "not everyone got into a second Raid")
    return problems
