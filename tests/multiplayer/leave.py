"""Leaving through the Esc menu. First one leaves a Raid started with a launch option. Then three play a Raid from the
menu: a guest tries the menu and leaves, the host leaves, and they all play a second Raid without restarting."""

import time

from player import Player, wait_until

PROBE = "res://tests/multiplayer/leave_probe.tscn"
TIMEOUT_SECONDS = 45
# In joining order.
PARTS = ["host", "guest", "stayer"]


def start(part, logs, is_slow, options=()):
    own_folder = logs / f"leave_{part}-files"
    own_folder.mkdir()
    markers = logs / "leave-markers"
    markers.mkdir(exist_ok=True)
    return Player(f"leave_{part}", logs, is_slow, PROBE, options, environment={
        "PROBE_PART": part,
        "PROBE_MARKERS": str(markers),
        # Where Godot remembers the name and address, on Windows and on Linux: not those of whoever runs this.
        "APPDATA": str(own_folder),
        "XDG_DATA_HOME": str(own_folder),
    })


def play(logs, players, is_slow):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    # Alone, and gone before the others host, because they need the port.
    players["launched"] = launched = start("launched", logs, is_slow, ["--host"])
    wait_until(lambda: launched.process.poll() is not None, "leave_launched to stop", deadline)
    for count, part in enumerate(PARTS, start=1):
        players[part] = start(part, logs, is_slow)
        host = players["host"]
        wait_until(lambda: any(report["what"] == f"lobby 1 of {count}" for report in host.reports())
                   or host.process.poll() is not None, f"{part} to appear in the Lobby", deadline)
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
        expect("gave up" not in reports, f"leave_{part} gave up, on the screen {reports.get('gave up', {}).get('screen')}")
    if problems:
        return problems

    again = seen["launched"].get("hosted again", {})
    expect(again.get("screen") == "Lobby",
           f"after leaving a launched Raid, Host did not open the Lobby: {again.get('screen')}")

    menu, resumed = seen["guest"]["menu"], seen["guest"]["resumed"]
    expect(menu["open"], "Esc did not open the menu")
    expect(not menu["crosshair_while_open"], "the crosshair showed over the menu")
    expect(menu["moved"] < 0.5, f"the Raider moved {menu['moved']:.1f} px while the menu was open")
    expect(menu["shots"] == 0, "the Raider shot while the menu was open")
    expect(not menu["open_after_resume"] and menu["crosshair_after_resume"], "Resume did not close the menu")
    expect(menu["shots_after_resume"] == 0, "clicking Resume fired a Shot")
    expect(resumed["moved"] > 5 and resumed["shots"] > 0, "the Raider does not move and shoot after Resume")

    host, guest, stayer = seen["host"], seen["guest"], seen["stayer"]
    expect(guest["left"]["message"] == "", f"leaving showed the guest a message: {guest['left']['message']}")
    expect(stayer["guest gone"]["raiders"] == 2, "the Raider who left is still there for the others")
    expect(host["behind the menu"]["moved"] > 5, "the Raid did not go on for those who stayed")
    expect(not host["behind the menu"]["paused"], "the menu paused the game")
    warning = host["warning"]
    expect(warning["shows"] and warning["screen"] == "Game", "the host was not warned before leaving")
    expect(not warning["shows_after_reopening"], "the menu did not start over after the host backed out")
    expect(host["left"]["message"] == "", f"leaving showed the host a message: {host['left']['message']}")
    expect(stayer["host left"]["message"] == "The connection to the host ended",
           f"the stayer was not told that the host left: {stayer['host left']['message']}")
    expect(guest["refused"]["message"] == "A Raid is running, try again when it is over",
           f"the guest got back into the Raid they had left: {guest['refused']['message']}")
    for part in (host, guest, stayer):
        expect("second raid" in part, "not everyone got into a second Raid")
    return problems
