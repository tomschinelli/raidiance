"""Lets only one visibility check run on a PC at a time, because it uses real windows and the keyboard."""

import tempfile
import time
from pathlib import Path

try:
    import msvcrt

    def lock(file):
        msvcrt.locking(file.fileno(), msvcrt.LK_NBLCK, 1)
except ImportError:
    import fcntl

    def lock(file):
        fcntl.flock(file, fcntl.LOCK_EX | fcntl.LOCK_NB)

# Outside the project, so that all worktrees share it.
LOCK_FILE = Path(tempfile.gettempdir()) / "raidiance-visibility.lock"


def wait_for_turn():
    """Returns the open lock file. The turn lasts until it is closed, or until this process ends in any way."""
    file = LOCK_FILE.open("a")
    said = False
    while True:
        try:
            lock(file)
            return file
        except OSError:
            if not said:
                print("Waiting for another visibility check on this PC to end", flush=True)
                said = True
            time.sleep(1)
