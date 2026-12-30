"""PROTOTYPE. Opens the game in two real windows, as a Host and a player who joined in the Lobby.

    python tests/multiplayer/lamps_photos.py --poses POSES.json --out FOLDER
        Both take each pose and save what they see: FOLDER/NAME_host.png and FOLDER/NAME_guest.png. A pose is
        {"name": "ring", "host": {"at": [640, 520], "aim": [100, 0], "lamp": "Ring", "mode": 2, "hold": ["attack"]},
         "guest": {...}, "options": {"0": 2}, "panel": false, "stalkers": [[700, 400]]}. The places are in pixels of the
        test Room. "wards": {"BigDummy": [SEED, OPEN, EFFECT, FILLED, FILLED, FILLED, SIZE]} sets the grid of an Enemy whose name
        starts like this, and "options" also starts again with all Enemies. The aim is seen from the Raider, and the options are by their number in PrototypeOptions.AtStart.

    python tests/multiplayer/lamps_photos.py --smoothness SECONDS
        Both walk around with their Lanterns, and it prints how long the frames took.

Leave the mouse and the keyboard alone meanwhile. Build first with `dotnet build`.
"""

import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(PROJECT / "tests"))
from game_port import PORT_VARIABLE, free_port  # noqa: E402
from logged_errors import errors_in  # noqa: E402

PROBE = "res://tests/multiplayer/lamps_photos.tscn"
POSITIONS = {"host": "0,40", "guest": "1160,40"}


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--poses", type=Path)
    parser.add_argument("--out", type=Path)
    parser.add_argument("--smoothness", metavar="SECONDS", type=float)
    parser.add_argument("--vsync", action="store_true", help="measure with it, as a player has it")
    parser.add_argument("--size", default="1152x648")
    options = parser.parse_args()
    out = (options.out or Path(tempfile.mkdtemp(prefix="raidiance-lamps-"))).resolve()
    out.mkdir(parents=True, exist_ok=True)
    poses = json.loads(options.poses.read_text(encoding="utf-8")) if options.poses else []
    gives_up_after = 15 + 3 * len(poses) + (options.smoothness or 0)

    port, processes, logs = free_port(), [], []
    with tempfile.TemporaryDirectory(prefix="raidiance-lamps-files-", ignore_cleanup_errors=True) as files:
        try:
            for part, position in POSITIONS.items():
                markers, own = Path(files, "markers"), Path(files, part)
                markers.mkdir(exist_ok=True)
                own.mkdir()
                logs.append(out / f"{part}.log")
                environment = os.environ | {
                    "PROBE_PART": part, "PROBE_MARKERS": str(markers), "PROBE_GIVE_UP_AFTER": str(gives_up_after),
                    "APPDATA": str(own), "XDG_DATA_HOME": str(own), PORT_VARIABLE: str(port),
                    "LAMPS_FOLDER": str(out), "LAMPS_POSES": json.dumps(poses),
                }
                if options.smoothness:
                    environment["LAMPS_SMOOTHNESS"] = str(options.smoothness)
                vsync = ["--disable-vsync"] if options.smoothness and not options.vsync else []
                with logs[-1].open("w") as output:
                    processes.append(subprocess.Popen(
                        [shutil.which("godot"), "--verbose", *vsync, "--path", str(PROJECT), "--resolution", options.size,
                         "--position", position, PROBE], stdout=output, stderr=subprocess.STDOUT, env=environment))
                time.sleep(0.5)
            for process in processes:
                process.wait(gives_up_after + 15)
        finally:
            for process in processes:
                if process.poll() is None:
                    process.kill()
                    process.wait()

    failed = False
    for log in logs:
        lines = log.read_text(encoding="utf-8", errors="replace").splitlines()
        for line in lines:
            if line.startswith("PROBE ") and ("smoothness" in line or "gave up" in line):
                print(log.stem, line[6:])
                failed |= "gave up" in line
        errors = errors_in(lines)
        if errors:
            failed = True
            print(log.stem, "logged", len(errors), "errors, first:", *lines[errors[0]:errors[0] + 12], sep="\n")
    print("Pictures and logs:", out)
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
