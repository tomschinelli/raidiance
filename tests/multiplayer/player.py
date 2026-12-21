"""One running instance of the game without a window, as the sessions of check.py use it."""

import json
import os
import shutil
import subprocess
import time
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
# As slow as a busy CI machine can get, which shows what happens in the wrong order only when frames are far apart.
SLOW_FRAMES_PER_SECOND = 10

ERROR_CONTEXT_LINES = 12


class Player:
    def __init__(self, part, logs, is_slow, probe, options=(), environment=None):
        self.part = part
        self.log = logs / f"{part}.log"
        pace = ["--max-fps", str(SLOW_FRAMES_PER_SECOND)] if is_slow else []
        with self.log.open("w") as output:
            self.process = subprocess.Popen(
                [shutil.which("godot"), "--headless", "--verbose", *pace, "--path", str(PROJECT), probe, "--", *options],
                stdout=output, stderr=subprocess.STDOUT,
                env=os.environ | {"PROBE_PART": part} | (environment or {}))

    def lines(self):
        return self.log.read_text(encoding="utf-8", errors="replace").splitlines()

    def errors(self):
        """The index of each line that logs one."""
        lines = self.lines()
        # Godot reports a sound that still plays when the game quits as a leak, which is no fault of the game.
        # Only --verbose names what leaked, so that anything else still counts.
        leaked = [line for line in lines if line.startswith("Resource still in use: ")]
        only_sounds = leaked and all("res://sounds/" in line for line in leaked)
        return [index for index, line in enumerate(lines) if "ERROR" in line
                and not (only_sounds and f"ERROR: {len(leaked)} resources still in use at exit" in line)]

    def problems_with_errors(self):
        errors = self.errors()
        if not errors:
            return []
        # With the lines after it, the first error shows its stack trace, so its log rarely needs opening.
        first = self.lines()[errors[0]:errors[0] + ERROR_CONTEXT_LINES]
        return [f"{self.part} logged {len(errors)} errors, first:\n" + "\n".join(first)]

    def reports(self):
        # The last line may still be half written.
        return [json.loads(line[6:]) for line in self.lines()
                if line.startswith("PROBE ") and line.endswith("}")]


def wait_until(condition, what, deadline):
    while not condition():
        if time.monotonic() > deadline:
            raise TimeoutError(f"gave up waiting for {what}")
        time.sleep(0.05)
