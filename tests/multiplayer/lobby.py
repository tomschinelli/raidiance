"""From the menu into a Raid: some host and join by name, one leaves the Lobby, the others play until the host quits."""

import time

from player import Player, wait_until

PROBE = "res://tests/multiplayer/lobby_probe.tscn"
TIMEOUT_SECONDS = 45

# In joining order. The names are typed into the menu, and the spaces around one are not part of it.
NAMES = {
    "lobby_host": " Anna ",
    "lobby_guest": "Ben",
    # Presses Leave in the Lobby once everyone is there.
    "lobby_leaver": "Cleo",
    # Closes the game during the Raid.
    "raid_leaver": "",
}
# Has the host's permission to join, but gets it only once the host has pressed Start, and must not get in either.
STRAGGLER = "straggler"
EVERYONE = ["Anna", "Ben", "Cleo", "Raider"]
STAYED = ["Anna", "Ben", "Raider"]
ADDRESS = "127.0.0.1"
# Nobody answers here. It is for a player whose Host is out of reach.
NOBODY_HOME = "10.255.255.1"
# No network ever gives this name an address.
NO_ADDRESS = "nobody.invalid"
# Join the Party once the Raid runs, and must not get in.
LATECOMER = "latecomer"
UNREACHABLE = "unreachable"
# In seconds. ENet's own patience of 30 seconds is too long to look at a menu that does nothing.
MOST_WAITING_FOR_NOBODY = 8
REFUSED_FOR_VERSION = "Your version does not match the host's"
REFUSED_FOR_START = "A Raid is starting, try again when it is over"
REFUSED_FOR_RAID = "A Raid is running, try again when it is over"
OUT_OF_REACH = "Could not reach the host"
# Only tools/export.py gives a build a version of its own.
VERSION = "Version dev"
PORT_IN_USE = "Could not host: UDP port {} is in use"


def start(part, name, address, logs, is_slow, port):
    own_folder = logs / f"{part}-files"
    own_folder.mkdir()
    return Player(part, logs, is_slow, port, PROBE, environment={
        "PROBE_NAME": name,
        "PROBE_ADDRESS": address,
        "PROBE_WRONG_ADDRESS": NO_ADDRESS,
        "PROBE_ANSWERED_FILE": str(logs / "straggler-answered"),
        "PROBE_STARTED_FILE": str(logs / "host-pressed-start"),
        "PROBE_EVERYONE": str(len(NAMES)),
        # The host stays until the latecomer has tried to join.
        "PROBE_DONE_FILE": str(logs / "latecomer-done"),
        # Where Godot remembers the name and address, on Windows and on Linux: not those of whoever runs this.
        "APPDATA": str(own_folder),
        "XDG_DATA_HOME": str(own_folder),
    })


def play(logs, players, is_slow, port):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    for count, (part, name) in enumerate(NAMES.items(), start=1):
        players[part] = start(part, name, ADDRESS, logs, is_slow, port)
        host = players["lobby_host"]
        wait_until(lambda: any(len(report["names"]) == count for report in host.reports())
                   or host.process.poll() is not None, f"{part} to appear in the Lobby", deadline)
        if host.process.poll() is not None:
            raise RuntimeError("the host stopped early; is another game using its port?")
    players[STRAGGLER] = start(STRAGGLER, "Finn", ADDRESS, logs, is_slow, port)
    wait_until(lambda: any(report["screen"] == "Game" for report in host.reports()), "the Raid to start", deadline)
    players[LATECOMER] = start(LATECOMER, "Dora", ADDRESS, logs, is_slow, port)
    players[UNREACHABLE] = start(UNREACHABLE, "Emil", NOBODY_HOME, logs, is_slow, port)
    for player in players.values():
        wait_until(lambda: player.process.poll() is not None, f"{player.part} to stop", deadline)


def problems_in(players):
    problems = []

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    for part, player in players.items():
        problems += player.problems_with_errors()
        reports = player.reports()
        is_host = part == "lobby_host"
        first = reports[0]
        lobby = [report for report in reports if report["screen"] == "Lobby"]
        raid = [report for report in reports if report["screen"] == "Game"]
        last = reports[-1]
        messages = [report["message"] for report in reports if report["message"]]

        if part in (STRAGGLER, LATECOMER, UNREACHABLE):
            expect(not raid, f"{part} got into the Raid")
            expect(all(len(report["names"]) == 0 for report in lobby), f"{part} was listed in a Lobby")
            if part == STRAGGLER:
                expect(messages[:1] == [REFUSED_FOR_START], f"{part} was not refused for the Raid: {messages[:1]}")
            elif part == LATECOMER:
                expect(messages[0] == REFUSED_FOR_RAID, f"{part} was not refused for the Raid: {messages[:1]}")
                expect(messages[1].startswith(PORT_IN_USE.format(player.port)), f"{part} did not see that the port is in use: {messages[1:2]}")
                expect(messages[-1] == REFUSED_FOR_RAID, f"{part} could not join again after hosting failed: {messages[-1:]}")
            else:
                expect(messages[:1] == [OUT_OF_REACH], f"{part} was not told that nobody has its first address: {messages[:1]}")
                expect(messages[-1:] == [OUT_OF_REACH] and last["address"] == NOBODY_HOME,
                       f"{part} was not told that the host is out of reach: {messages[-1:]}")
                waited = max(report["waited"] for report in reports)
                expect(0 <= waited <= MOST_WAITING_FOR_NOBODY, f"{part} waited {waited} seconds for nobody")
            continue

        if part == "lobby_guest":
            expect(messages[:1] == [REFUSED_FOR_VERSION], f"{part} was not refused for its version: {messages[:1]}")

        expect(first["screen"] == "MainMenu", f"{part} did not start in the menu")
        expect(first["version"] == VERSION, f"{part} does not see the version in the menu: {first['version']!r}")
        expect((first["name"], first["address"]) == ("", ""), f"{part} was not given empty fields at the first start")
        expect(any(report["names"] == EVERYONE for report in lobby), f"{part} never saw everyone in the Lobby")
        expect(all(report["may_start"] == is_host for report in lobby), f"{part} should {'' if is_host else 'not '}have the start button")
        expect(all(bool(report["own_address"]) == is_host for report in lobby),
               f"{part} should {'' if is_host else 'not '}see a local address")

        expect(any(report["router_question"] for report in lobby) == is_host,
               f"{part} should {'' if is_host else 'not '}be asked about the router")
        if is_host:
            expect(not lobby[-1]["router_question"], "the host is still asked about the router after answering no")

        if part == "lobby_leaver":
            expect(not raid, "whoever left the Lobby still got into the Raid")
            expect(last["screen"] == "MainMenu", "whoever left the Lobby is not back in the menu")
        else:
            expect(lobby[-1]["names"] == STAYED, f"{part} does not see exactly who stayed: {lobby[-1]['names']}")
            expect(any(report["raiders"] == len(STAYED) for report in raid), f"{part} never saw all Raiders")
            expect({report["party_size"] for report in raid} == {len(STAYED)},
                   f"{part} did not have a Party of {len(STAYED)} for the whole Raid")
            expect(not any(report["overlap"] for report in raid), f"{part} saw Raiders start inside each other")
        if part in ("lobby_host", "lobby_guest"):
            expect(any(report["raiders"] == len(STAYED) - 1 for report in raid), f"{part} still sees the Raider who left")
        if part == "lobby_guest":
            expect(last["screen"] == "MainMenu", "the guest is not back in the menu after the host left")
        if part in ("lobby_guest", "lobby_leaver"):
            expect((last["name"], last["address"]) == (NAMES[part], ADDRESS), f"{part}'s name and address were not remembered")

    return problems
