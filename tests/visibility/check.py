"""Checks what two players see of each other, on the pictures drawn in two real windows.

Needs a screen and a graphics card.
Fails on any wrong picture and on any error an instance logs.
"""

import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
PROBE = "res://tests/visibility/probe.tscn"
TIMEOUT_SECONDS = 70
RIGHT, DOWN, LEFT, UP = 0, 90, 180, 270

# How much a Raider changes the colour of the pixel it stands on, from 0 to 1.
CLEARLY_VISIBLE = 0.1
INVISIBLE = 0.004


def pose(name, host, guest, host_sees_guest, guest_sees_host, points=None):
    return {
        "name": name,
        "host": {"at": host[:2], "aim": host[2], "points": points or {}},
        "guest": {"at": guest[:2], "aim": guest[2]},
        "expected": {"host": host_sees_guest, "guest": guest_sees_host},
    }


# The test Room's Light Source stands at (512, 384) and reaches 384 px.
POINTS = {
    "lit floor": (420, 590),
    "wall top": (376, 500),
    "dark floor left": (250, 700),
    "dark floor right": (860, 640),
}
POSES = [
    pose("face to face in Light", (440, 420, RIGHT), (600, 420, LEFT), True, True),
    pose("guest has their back to the host", (440, 420, RIGHT), (600, 420, RIGHT), True, False),
    pose("30 and 82 degrees away from the aim", (440, 420, 30), (600, 420, 98), True, False),
    pose("both lit, with a pillar between them", (300, 440, 45), (420, 560, 225), False, False),
    pose("same lit host, seen past the pillar", (300, 440, LEFT), (560, 440, LEFT), False, True),
    pose("same lit guest, seen past the pillar", (600, 560, LEFT), (420, 560, LEFT), True, False),
    pose("guest in Darkness", (640, 600, 32), (800, 700, 212), False, True),
    pose("guest in Shadow of the pillar", (200, 563, RIGHT), (288, 563, UP), False, False),
    pose("lit guest far away", (100, 384, RIGHT), (620, 384, RIGHT), True, False),
    pose("looking left", (640, 640, LEFT), (640, 400, UP), False, False, POINTS),
    pose("looking right", (640, 640, RIGHT), (640, 400, UP), False, False, POINTS),
]


def play(logs):
    processes = {}
    try:
        for number, part in enumerate(("host", "guest")):
            options = ["--host"] if part == "host" else ["--join", "127.0.0.1"]
            environment = os.environ | {"PROBE_PART": part, "PROBE_POSES": json.dumps(POSES)}
            with (logs / f"{part}.log").open("w") as output:
                processes[part] = subprocess.Popen(
                    [shutil.which("godot"), "--path", str(PROJECT), "--resolution", "1152x648",
                     "--position", f"{40 + 300 * number},{60 + 200 * number}", PROBE, "--", *options],
                    stdout=output, stderr=subprocess.STDOUT, env=environment)
        for process in processes.values():
            process.wait(TIMEOUT_SECONDS)
    finally:
        for process in processes.values():
            if process.poll() is None:
                process.kill()
                process.wait()


def problems_in(logs):
    problems = []

    def expect(condition, problem):
        if not condition:
            problems.append(problem)

    for part in ("host", "guest"):
        lines = (logs / f"{part}.log").read_text(encoding="utf-8", errors="replace").splitlines()
        errors = [line for line in lines if "ERROR" in line]
        expect(not errors, f"{part} logged {len(errors)} errors, first: {errors[:1]}")
        reports = [json.loads(line[6:]) for line in lines if line.startswith("PROBE ")]
        poses = {report["pose"]: report for report in reports if "pose" in report}
        walks = [report for report in reports if "walked" in report]
        if len(poses) != len(POSES) or not walks:
            problems.append(f"{part} did not finish")
            continue

        for wanted in POSES:
            shows = poses[wanted["name"]]["other_shows"]
            if wanted["expected"][part]:
                expect(shows > CLEARLY_VISIBLE, f"{part} cannot see the other: {wanted['name']} ({shows:.3f})")
            else:
                expect(shows < INVISIBLE, f"{part} sees the other: {wanted['name']} ({shows:.3f})")

        if part == "host":
            left, right = (poses[name]["brightness"] for name in ("looking left", "looking right"))
            expect(0 < left["dark floor left"] < 0.05, "Twilight should be faint but not black")
            expect(right["dark floor left"] < left["dark floor left"], "it should be darker than Twilight behind you")
            expect(right["dark floor left"] < right["lit floor"] < left["lit floor"] / 2,
                   "a lit floor behind you should only glow faintly")
            expect(left["wall top"] > 2 * right["wall top"], "the top of a wall in front of you should be visible")
            expect(right["dark floor right"] > left["dark floor right"], "Twilight should show in front of you")
        else:
            expect(walks[0]["walked"] > 100, f"the host stopped moving out of view ({walks[0]['walked']:.0f} px)")
            expect(walks[0]["largest_step"] < 32, f"the host jumped {walks[0]['largest_step']:.0f} px out of view")
            expect(walks[0]["shows_at_once"] > CLEARLY_VISIBLE, "the walking host popped in late")
    return problems


def main():
    subprocess.run(["dotnet", "build", "--verbosity", "quiet", "-nologo"], cwd=PROJECT, check=True)
    logs = Path(tempfile.mkdtemp(prefix="raidiance-visibility-"))
    try:
        play(logs)
        problems = problems_in(logs)
    except subprocess.TimeoutExpired:
        problems = ["gave up waiting for the game to stop"]

    if problems:
        print("FAILED", *problems, f"Logs: {logs}", sep="\n- ")
        return 1
    shutil.rmtree(logs)
    print(f"Passed with {len(POSES)} poses")
    return 0


if __name__ == "__main__":
    sys.exit(main())
