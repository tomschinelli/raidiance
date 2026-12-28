"""Starts the instances of the game for one part of check.py, and reads what they logged."""

import json
import os
import shutil
import subprocess
import sys
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(PROJECT / "tests"))
from game_port import PORT_VARIABLE, free_port  # noqa: E402
from logged_errors import errors_in  # noqa: E402

PROBE = "res://tests/visibility/probe.tscn"
TIMEOUT_SECONDS = 70
# In windows of this size, unless a part says otherwise.
WINDOW = (1152, 648)
RIGHT, DOWN, LEFT, UP = 0, 90, 180, 270

# How much a Raider changes the colour of the pixel it stands on, from 0 to 1.
CLEARLY_VISIBLE = 0.1
INVISIBLE = 0.004


def start(logs, port, part, instance, size, position, poses, *options):
    environment = os.environ | {"PROBE_PART": part, "PROBE_INSTANCE": instance, "PROBE_POSES": json.dumps(poses),
                                PORT_VARIABLE: str(port)}
    with (logs / f"{instance}.log").open("w") as output:
        return subprocess.Popen(
            [shutil.which("godot"), "--verbose", "--path", str(PROJECT), "--resolution", "{}x{}".format(*size),
             "--position", "{},{}".format(*position), PROBE, "--", *options],
            stdout=output, stderr=subprocess.STDOUT, env=environment)


def run_together(logs, part, instances):
    port = free_port()
    processes = []
    try:
        for instance in instances:
            processes.append(start(logs, port, part, *instance))
        for process in processes:
            process.wait(TIMEOUT_SECONDS)
    finally:
        for process in processes:
            if process.poll() is None:
                process.kill()
                process.wait()


def read_log(logs, instance):
    lines = (logs / f"{instance}.log").read_text(encoding="utf-8", errors="replace").splitlines()
    errors = [lines[index] for index in errors_in(lines)]
    problems = [f"{instance} logged {len(errors)} errors, first: {errors[:1]}"] if errors else []
    return [json.loads(line[6:]) for line in lines if line.startswith("PROBE ")], problems
