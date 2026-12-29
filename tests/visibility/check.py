"""Checks what two players see of each other, on the pictures drawn in two real windows, that the host's
rules say the same there and all over the test Room, whom a Stalker notices, when it shows and that it
blocks a Raider, and then that Line of Sight lines up with the walls in a window that is stretched and
zoomed. A Raider who is struck must see the red edge and the health bar without any pixel getting darker.
One who is Downed must see washed-out colours and the word "Downed", and still see all round. While one is
revived, both Raiders see a ring that fills. When the Party is wiped out, that shows over the Level. With
company, a Raider reads the other on the Party List, in a light colour, and nothing when alone.

Each part has a script here for the poses and the verdict, such as sweep.py, and one that plays it in the game, such as
sweep.gd. What the parts share is in instances.py and part.gd. floor.py and floor.gd compare the rules with the floor.

Needs a screen and a graphics card. Only one of these checks runs on a PC at a time, also with --shoot and from
another worktree: a second one says so, waits, and then runs.
Fails on any wrong picture and on any error an instance logs.

With --only PART it checks just that part, for trying things out; run all of them before you are done.

With --shoot X,Y it only photographs one spot instead: one Raider stands at X,Y of the test Room, presses
--press ACTION if given, and the window is saved as a PNG to --out PATH or a temporary file.
--stalker X,Y,DEGREES stands a Stalker there, facing that way (0 is right, 90 down), for the Raider to look at,
and --health SHARE hurts it until that share is left, such as 0.4. --close-up enlarges the Stalker, or else the Raider.
--light X,Y lays the portable Light Source there, such as beside a practice dummy.
--downed makes the Raider Downed, after the action, while another stands out of sight, so that the Raid goes on.
--debug-view shows the F3 view from the start.

To photograph a movement, add --times SECONDS,SECONDS,... to --press, such as --press attack --times 0,0.05,0.1.
The key is held for a tenth of a second. Each picture is the first one drawn at or after its time after the key
press, and its file name ends in that time, such as swing-0.05s.png for --out swing.png.
"""

import argparse
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

import downed
import health
import party
import players
import result
import scaled
import stalker
import sweep
from instances import PROJECT, WINDOW, read_log, run_together
from turn import wait_for_turn

# One after the other, because each part hosts.
PARTS = {
    "players": players,
    "stalker": stalker,
    "health": health,
    "downed": downed,
    "result": result,
    "party": party,
    "scaled": scaled,
    "sweep": sweep,
}


def shoot(logs, pose, out):
    out = Path(out or logs.with_name(f"{logs.name}.png")).resolve()
    # One picture for each time, or else one of the settled game.
    pictures = [out.with_name(f"{out.stem}-{time:g}s{out.suffix}") for time in pose["times"]] or [out]
    for picture in pictures:
        picture.unlink(missing_ok=True)
    pose = pose | {"pictures": [str(picture) for picture in pictures]}
    try:
        run_together(logs, "photo", [("photographer", WINDOW, (40, 60), [pose], "--host")])
    except subprocess.TimeoutExpired:
        pass
    _, problems = read_log(logs, "photographer")
    if problems or not all(picture.exists() for picture in pictures):
        print("FAILED", *problems, f"Logs: {logs}", sep="\n- ")
        return 1
    shutil.rmtree(logs)
    print(*pictures, sep="\n")
    return 0


def numbers(count):
    def parse(text):
        values = [float(number) for number in text.split(",")]
        if len(values) != count:
            raise ValueError
        return values
    parse.__name__ = f"list of {count} numbers"
    return parse


def seconds(text):
    return sorted({float(number) for number in text.split(",")})


def share(text):
    value = float(text)
    if not 0 < value <= 1:
        raise ValueError
    return value


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--only", metavar="PART", choices=PARTS, help=", ".join(PARTS))
    parser.add_argument("--shoot", metavar="X,Y", type=numbers(2))
    parser.add_argument("--press", metavar="ACTION", default="")
    parser.add_argument("--times", metavar="SECONDS,...", type=seconds, default=[])
    parser.add_argument("--debug-view", action="store_true")
    parser.add_argument("--stalker", metavar="X,Y,DEGREES", type=numbers(3))
    parser.add_argument("--light", metavar="X,Y", type=numbers(2))
    parser.add_argument("--health", metavar="SHARE", type=share, default=1)
    parser.add_argument("--close-up", action="store_true")
    parser.add_argument("--downed", action="store_true")
    parser.add_argument("--out", metavar="PATH")
    arguments = parser.parse_args()
    if arguments.times and (not arguments.press or arguments.downed):
        parser.error("--times goes with --press, and not with --downed")

    # Held until the process ends.
    turn = wait_for_turn()
    subprocess.run(["dotnet", "build", "--verbosity", "quiet", "-nologo"], cwd=PROJECT, check=True)
    # A fresh clone has none of the art imported yet, and running the game does not import it.
    subprocess.run([shutil.which("godot"), "--headless", "--path", str(PROJECT), "--import"],
                   capture_output=True, check=True)
    logs = Path(tempfile.mkdtemp(prefix="raidiance-visibility-"))
    if arguments.shoot:
        pose = {"at": arguments.shoot, "press": arguments.press, "stalker": arguments.stalker, "light": arguments.light,
                "health": arguments.health, "close_up": arguments.close_up,
                "downed": arguments.downed, "times": arguments.times, "debug_view": arguments.debug_view}
        return shoot(logs, pose, arguments.out)
    parts = {arguments.only: PARTS[arguments.only]} if arguments.only else PARTS
    try:
        for name, part in parts.items():
            run_together(logs, name, part.INSTANCES)
        problems = [problem for part in parts.values() for problem in part.problems_in(logs)]
    except subprocess.TimeoutExpired:
        problems = ["gave up waiting for the game to stop"]

    if problems:
        print("FAILED", *problems, f"Logs: {logs}", sep="\n- ")
        return 1
    shutil.rmtree(logs)
    if arguments.only:
        print(f"Passed, but only the part {arguments.only}")
        return 0
    print(f"Passed with {len(players.POSES)} poses, {len(stalker.STALKER_POSES)} with a Stalker and {len(scaled.EDGE_POSES)} in a scaled window, "
          f"and a sweep from {len(sweep.SWEEP_POSES)} viewpoints")
    return 0


if __name__ == "__main__":
    sys.exit(main())
