"""Measures how long the host's ticks take with 6 Stalkers after a Raider, and how garbage collection pauses them.

Plays the real game as host in a debug build, without a window. Fails if a tick or a garbage collection pause takes
longer than a frame at 60 per second, or if the Stalkers were not after the Raider. Run it alone: other work on the
PC changes the timings.
"""

import argparse
import json
import os
import shutil
import statistics
import subprocess
import sys
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
PROBE = "res://tests/performance/probe.tscn"
FRAMES_PER_SECOND = 60
FRAME_MS = 1000 / FRAMES_PER_SECOND
STALKERS = 6
# For the Stalkers to notice the Raider, and .NET to compile what runs often.
WARM_UP_SECONDS = 10
DEFAULT_SECONDS = 120
BUILD_WITHIN_SECONDS = 180
# For starting and quitting, on top of what is measured.
SPARE_SECONDS = 30
# The first word of each state. Only a Strike makes them retreat here, as no one shoots them.
AFTER_RAIDER = ("chasing", "circling", "approaching", "winding", "lunging", "retreating")
# Now and then one loses sight of the Raider for a moment.
LEAST_AFTER_RAIDER = 0.9


def build():
    subprocess.run(["dotnet", "build", "--verbosity", "quiet", "-nologo"], cwd=PROJECT, check=True,
                   timeout=BUILD_WITHIN_SECONDS)
    # A fresh clone has none of the art imported yet, and running the game does not import it.
    subprocess.run([shutil.which("godot"), "--headless", "--path", str(PROJECT), "--import"],
                   capture_output=True, check=True, timeout=BUILD_WITHIN_SECONDS)


def play(seconds):
    """What the probe measured. subprocess.run kills the game if it takes too long."""
    environment = os.environ | {"PROBE_SECONDS": str(seconds), "PROBE_WARM_UP_SECONDS": str(WARM_UP_SECONDS)}
    game = subprocess.run(
        [shutil.which("godot"), "--headless", "--max-fps", str(FRAMES_PER_SECOND), "--path", str(PROJECT), PROBE,
         "--", "--host"],
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT, env=environment, encoding="utf-8", errors="replace",
        timeout=WARM_UP_SECONDS + seconds + SPARE_SECONDS)
    lines = game.stdout.splitlines()
    reported_at = next((number for number, line in enumerate(lines) if line.startswith("PROBE ")), len(lines))
    # Only until then, because Godot reports a sound that still plays when the game quits as a leak.
    has_errors = any("ERROR" in line for line in lines[:reported_at])
    if game.returncode != 0 or reported_at == len(lines) or has_errors:
        raise RuntimeError("the game failed; is another game using its port?\n" + "\n".join(lines[:reported_at]))
    return json.loads(lines[reported_at].removeprefix("PROBE "))


def describe(measured):
    ticks, pauses, waiting = measured["tick_ms"], measured["pause_ms"], measured["waiting_for_finalizer"]
    decisions = sum(measured["doing"].values())
    doing = sorted(measured["doing"].items(), key=lambda entry: -entry[1])
    return [
        f"{measured['stalkers']} Stalkers were " + ", ".join(f"{state} {count / decisions:.1%}" for state, count in doing),
        f"{len(ticks)} ticks: median {statistics.median(ticks):.2f} ms, longest {max(ticks):.1f} ms",
        f"{len(pauses)} garbage collections" + (
            f": longest pause {max(pauses):.1f} ms, up to {max(waiting)} objects waiting for a finalizer" if pauses else ", so this says nothing about their pauses"),
        f"{measured['allocated_bytes'] / len(ticks) / 1024:.1f} KB allocated per tick",
    ]


def problems_in(measured):
    problems = []
    if measured["stalkers"] != STALKERS:
        problems.append(f"there were {measured['stalkers']} Stalkers, not {STALKERS}")
    doing = measured["doing"]
    after_raider = sum(doing.get(state, 0) for state in AFTER_RAIDER) / sum(doing.values())
    if after_raider < LEAST_AFTER_RAIDER:
        problems.append(f"the Stalkers were after the Raider for only {after_raider:.0%} of the time")
    for what, times in (("tick", measured["tick_ms"]), ("garbage collection pause", measured["pause_ms"])):
        too_long = [time for time in times if time > FRAME_MS]
        if too_long:
            problems.append(f"{len(too_long)} times a {what} took longer than {FRAME_MS:.1f} ms, up to {max(too_long):.1f} ms")
    return problems


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--seconds", type=int, default=DEFAULT_SECONDS,
                        help=f"how long to measure, {DEFAULT_SECONDS} by default; less is only for trying things out, "
                             "because garbage collections are rare")
    options = parser.parse_args()
    if options.seconds < 1:
        parser.error("--seconds takes 1 or more")

    try:
        build()
        measured = play(options.seconds)
    except subprocess.TimeoutExpired as error:
        print(f"FAILED\n- gave up after {error.timeout:.0f} seconds on: {' '.join(error.cmd)}")
        return 1
    except (subprocess.CalledProcessError, RuntimeError) as error:
        print(f"FAILED\n- {error}")
        return 1

    print(*describe(measured), sep="\n")
    problems = problems_in(measured)
    print(*(["FAILED", *problems] if problems else ["Passed"]), sep="\n- ")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
