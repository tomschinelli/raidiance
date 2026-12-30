"""PROTOTYPE. A Host and a player who joined in the Lobby fight practice dummies and Stalkers with their Lanterns and
Banelamps. Both have to see the same cells, and an Enemy dies only by the Banelamps that fit it. Then they are Downed.

It has two sessions, which run side by side: "fight" with practice dummies, and "fight_stalkers" with the rest.
"""

import time

from player import gather_in_lobby, problems_on_the_way, reports_by_what, start_from_menu, wait_until_all_stop

PROBE = "res://tests/multiplayer/fight_probe.tscn"
STALKERS_PROBE = "res://tests/multiplayer/fight_stalkers_probe.tscn"
GIVE_UP_AFTER_SECONDS = 90
TIMEOUT_SECONDS = 100
PARTS = ("host", "guest")
# In seconds, from one computer to the other.
ARRIVES_WITHIN = 0.2
# As WardNumbers has them: the seed, how far it is open, the effect, then the Patterns, and the size
# of the grid.
OPEN, EFFECT, FIRST_PATTERN = 1, 2, 3
DOES_NOT_FIT = 2
# In pixels, for a Ward that is not open yet.
TREMBLES_BY = 1.5
DUMMIES = {"DartDummy", "HornedDummy", "StarDummy", "BigDummy"}
SMALL = {"Dart", "Horned", "Star"}
# In pixels per second: 10% of a Stalker that Chases, with some to spare for others that push it.
FASTEST_IN_BEAM = 0.1 * 7.5 * 1.1 * 32 + 3


def play(logs, players, is_slow, port, session="fight", probe=PROBE):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    gather_in_lobby(lambda part: start_from_menu(session, part, logs, is_slow, port, probe, GIVE_UP_AFTER_SECONDS),
                    PARTS, players, deadline)
    wait_until_all_stop(players, deadline)


def play_with_stalkers(logs, players, is_slow, port):
    play(logs, players, is_slow, port, "fight_stalkers", STALKERS_PROBE)


def problems_in(players):
    seen = reports_by_what(players)
    problems = problems_on_the_way(players, seen)
    if problems:
        return problems

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    host, guest = (seen[part] for part in PARTS)
    problems += other_enemies(host, guest)

    def alive(what):
        return {name.split("_")[0] for name, enemy in host[what]["enemies"].items() if not enemy["dead"]}

    # How many cells of a Pattern are completely filled. Each one adds 41 to its cell, and an empty one adds 1.
    def filled(what, start):
        cells = next(enemy["cells"] for name, enemy in host[what]["enemies"].items() if name.startswith(start + "_"))
        return sum(cell % 128 >= 41 for cell in cells)

    for what, expected in (("start", DUMMIES | SMALL), ("only dummies", DUMMIES), ("dummies are back", DUMMIES)):
        expect(alive(what) == expected, f"{what}: {sorted(alive(what))} are there, not {sorted(expected)}")

    expect(filled("half filled at 21", "BigDummy") > 0, "nothing of the big one is filled at 21")
    for what, size in (("start", 21), ("changed to 14", 14), ("changed to 7", 7), ("changed to 21", 21)):
        for part in PARTS:
            seen_now = seen[part][what]
            sizes = {len(enemy["cells"]) for enemy in seen_now["enemies"].values()}
            expect(seen_now["grid_size"] == size and sizes == {size * size},
                   f"{what}: the {part} has the size {seen_now['grid_size']} and grids of {sorted(sizes)} cells")
            # A cell that is hidden and empty has 1 for each Pattern that goes through it, and there are up to 3.
            expect(all(cell <= 3 for enemy in seen_now["enemies"].values() for cell in enemy["cells"]),
                   f"{what}: the {part} has a grid that is not closed and empty")

    for focuses in PARTS:
        for part in PARTS:
            grips, lets_go = seen[part][f"{focuses} grips"], seen[part][f"{focuses} lets go"]
            print(f"fight: while the {focuses} Focuses, the {part} has {grips}")
            expect(abs(grips["trembles"] - TREMBLES_BY) < 0.01 and 0.05 <= grips["pulse"] <= 0.201 and grips["moves"] == 0,
                   f"the {part} sees another grip of the {focuses}: {grips}")
            expect(grips["hums"] == [focuses], f"the {part} hears {grips['hums']} hum, not the {focuses}")
            expect((grips["vibrates"] > 0) == (part == focuses), f"while the {focuses} Focuses, the {part} has {grips}")
            expect(not any(value for name, value in lets_go.items() if name != "what"), f"after the {focuses} let go, the {part} still has {lets_go}")
    for part in PARTS:
        opens, closes = seen[part]["opens"], seen[part]["closes"]
        print(f"fight: while a Ward opens, the {part} hears {opens}")
        expect(len(opens["opened_after"]) == 1 and opens["is_open"] and opens["settles"] and opens["brightest"] > 0.5,
               f"the {part} hears a Ward open like this: {opens}")
        expect(10 <= len(opens["ticks_after"]) <= 18, f"the {part} hears {len(opens['ticks_after'])} ticks of a Ward")
        expect(not closes["ticks_after"] and not closes["opened_after"], f"the {part} hears a Ward close: {closes}")
    for what, target in (("host focuses", "DartDummy"), ("guest focuses", "HornedDummy")):
        expect(host[what]["dead"] and guest[what]["dead"], f"{what}: the {target} is not dead for both")
        for part in PARTS:
            aimed = seen[part][what + " hud"]["aimed"]
            expect(aimed.startswith(target), f"{what}: the {part} sees the grid of {aimed or 'nobody'}")
        problems += late_cells(what, host[what]["samples"], guest[what]["samples"])
    for target in ("HornedDummy", "StarDummy"):
        expect(filled("wrong on " + target, target) == 0, f"the Lines fill the {target}")
        effects = guest["wrong effects on " + target]["effects"]
        expect(effects == [DOES_NOT_FIT] * 4, f"the Lines on the {target} have the effects {effects}")

    counts = [filled(f"big one {state} with {lamp}", "BigDummy")
              for lamp in ("Ring", "Wedge", "Lines") for state in ("half filled", "filled")]
    print("fight: cells of the big one that are filled, step by step:", counts)
    expect(counts == sorted(set(counts)), f"the filled cells of the big one go {counts}")
    expect("BigDummy" in alive("big one half filled with Lines"), "the big one dies too early")
    expect("BigDummy" not in alive("big one filled with Lines"), "the big one does not die by all three")
    return problems


def problems_with_stalkers_in(players):
    seen = reports_by_what(players)
    problems = problems_on_the_way(players, seen)
    if problems:
        return problems

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    host, guest = (seen[part] for part in PARTS)
    problems += other_enemies(host, guest)
    fought = host["fought a stalker"]
    print("fight: in the beam, the Stalker was", fought["states"], f"and walked at most {fought['fastest']:.0f} pixels a second")
    expect(fought["dead"] and guest["fought a stalker"]["dead"], "the Stalker is not dead for both")
    expect(not {"winding up", "lunging"} & set(fought["states"]), "the Stalker Strikes in the beam")
    expect(fought["fastest"] <= FASTEST_IN_BEAM, f"the Stalker walks {fought['fastest']:.0f} pixels a second in the beam")
    problems += late_cells("fought a stalker", fought["samples"], guest["fought a stalker"]["samples"])
    states = host["provoked one"]["states"]
    print("fight: with Banelight on it, the Stalker was", states)
    expect(any(state.startswith("chasing") for state in states) and "lunging" in states,
           f"a Stalker in Banelight does not attack: {states}")

    for part in PARTS:
        expect(seen[part]["guest goes down"]["downed"], f"the {part} does not see the guest Downed")
        expect(not seen[part]["guest is revived"]["downed"], f"the {part} does not see the guest revived")
        expect(seen[part]["raid ends"]["result"], f"the Raid does not end for the {part}")
    return problems


def other_enemies(host, guest):
    for what in host:
        if "enemies" not in host[what]:
            continue
        one, other = host[what]["enemies"], guest[what]["enemies"]
        if one.keys() != other.keys():
            yield f"{what}: the two see other Enemies: {sorted(one)} and {sorted(other)}"
        for name in one.keys() & other.keys():
            if one[name]["cells"] != other[name]["cells"]:
                yield f"{what}: the two see other cells of {name}"
            if one[name]["dead"] != other[name]["dead"]:
                yield f"{what}: {name} is dead for only one of the two"


# Whatever the guest saw, the Host had a moment before.
def late_cells(what, at_host, at_guest):
    delays = []
    for arrived, numbers in at_guest[1:]:
        # The last time that the Host had it before.
        times = [at for at, same in at_host if same == numbers]
        if not times:
            yield f"{what}: the guest saw {numbers}, which the Host never had"
            return
        delays.append(min((arrived - at for at in times), key=abs))
    if len(delays) < 10:
        yield f"{what}: the guest saw only {len(delays)} changes of the cells"
        return
    print(f"fight: {what}: {len(delays)} changes of the cells reached the guest after "
          f"{min(delays) * 1000:.0f} to {max(delays) * 1000:.0f} ms")
    if max(delays) > ARRIVES_WITHIN:
        yield f"{what}: cells reached the guest only after {max(delays):.2f} s"
