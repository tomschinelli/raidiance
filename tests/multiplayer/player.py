"""One running instance of the game without a window, as the sessions of check.py use it."""

import json
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(PROJECT / "tests"))
from logged_errors import errors_in  # noqa: E402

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

    def problems_with_errors(self):
        errors = errors_in(self.lines())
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


def before_host_left(reports, host):
    """The reports without a last one that fell while the host was leaving, when some or all Raiders are already gone."""
    return reports[:-1] if reports and host not in reports[-1]["raiders"] else reports
