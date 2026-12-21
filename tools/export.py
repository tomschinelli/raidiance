"""Exports the current code as a Windows build that runs without Godot or .NET, ready to zip and send.

    python tools/export.py

The build carries a version made from the date and hash of the last commit, and from what has changed since. The menu
shows it, and the Host refuses anyone with another one. A release gives its own with --version instead.
Each export replaces the one before.
Needs Godot on the PATH with its .NET export templates, and the .NET SDK.
"""

import argparse
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

PROJECT = Path(__file__).resolve().parent.parent
BUILDS = PROJECT / "builds"
BUILD = BUILDS / "raidiance"
# Becomes the build only once it works, so that a failure leaves the last one as it was.
UNFINISHED = BUILDS / "unfinished"
REPLACED = BUILDS / "replaced"
PROGRAM = UNFINISHED / "raidiance.exe"
# Holds the game's code and .NET itself. Without it the program starts, but only to complain.
DOTNET_FOLDER = UNFINISHED / "data_raidiance_windows_x86_64"
PRESET = "Windows"
TEMPLATE = "windows_release_x86_64.exe"
EXPORT_WITHIN_SECONDS = 600
STARTS_WITHIN_SECONDS = 60
FRAMES_TO_TRY = 30
OUTPUT_LINES = 40


class Problem(Exception):
    """Something that whoever runs the export has to put right."""


def git(*arguments, environment=None):
    return subprocess.run(["git", *arguments], cwd=PROJECT, env=environment, capture_output=True, text=True,
                          check=True).stdout.strip()


def find_version():
    """Such as 2026-12-21-f08e895, with -changed- and a second hash if the code differs from that commit."""
    commit = git("show", "--no-patch", "--date=format:%Y-%m-%d", "--format=%cd-%h", "HEAD")
    with tempfile.TemporaryDirectory() as folder:
        # A copy, so that what is staged stays as it is.
        index = Path(folder) / "index"
        shutil.copy(PROJECT / git("rev-parse", "--git-path", "index"), index)
        environment = os.environ | {"GIT_INDEX_FILE": str(index)}
        git("add", "--all", environment=environment)
        files = git("write-tree", environment=environment)
    return commit if files == git("rev-parse", "HEAD^{tree}") else f"{commit}-changed-{files[:7]}"


def find_godot():
    godot = shutil.which("godot")
    if not godot:
        raise Problem("Godot is missing: put Godot 4.8 (.NET) on the PATH as godot")
    return godot


def check_templates(godot):
    # Such as 4.8.stable.mono.official.6b1d9928d, of which the templates' folder has the part up to mono.
    said = subprocess.run([godot, "--version"], capture_output=True, text=True, check=True).stdout.strip()
    version = re.match(r"(.+\.mono)\.", said)
    if not version:
        raise Problem(f"Godot {said} cannot export C#: put the .NET version of Godot 4.8 on the PATH")
    folder = Path(os.environ["APPDATA"]) / "Godot/export_templates" / version[1]
    if not (folder / TEMPLATE).is_file():
        raise Problem(f"Godot's .NET export templates are missing in {folder}\n"
                      f"To install them, open the project with: godot --editor --path \"{PROJECT}\"\n"
                      "Then choose Editor > Manage Export Templates > Download and Install, and run this again")


def remove(folder):
    if folder.exists():
        shutil.rmtree(folder)


def export(godot, version):
    BUILDS.mkdir(exist_ok=True)
    # Otherwise Godot takes the last build for a part of the game.
    (BUILDS / ".gdignore").touch()
    remove(UNFINISHED)
    UNFINISHED.mkdir()

    exported = subprocess.run(
        [godot, "--headless", "--path", str(PROJECT), "--export-release", PRESET, str(PROGRAM)],
        # raidiance.csproj puts the version into the game.
        env=os.environ | {"RAIDIANCE_VERSION": version}, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
        encoding="utf-8", errors="replace", timeout=EXPORT_WITHIN_SECONDS)
    if exported.returncode != 0 or not PROGRAM.is_file() or not DOTNET_FOLDER.is_dir():
        end = "\n".join(exported.stdout.splitlines()[-OUTPUT_LINES:])
        raise Problem(f"Godot could not export the game:\n{end}")


def try_out():
    """Opens the menu without a window, because Godot also calls an export that lacks some files a success."""
    tried = subprocess.run([str(PROGRAM), "--headless", "--quit-after", str(FRAMES_TO_TRY)], cwd=UNFINISHED,
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT, encoding="utf-8", errors="replace",
                           timeout=STARTS_WITHIN_SECONDS)
    if tried.returncode != 0 or "ERROR" in tried.stdout:
        start = "\n".join(tried.stdout.splitlines()[:OUTPUT_LINES])
        raise Problem(f"The build does not start without errors:\n{start}")


def replace_last_build():
    remove(REPLACED)
    if BUILD.exists():
        try:
            # Unlike removing it, this does all or nothing while the last build still runs.
            BUILD.rename(REPLACED)
        except OSError as error:
            raise Problem(f"Could not replace the last build, maybe because it still runs: {error}") from error
    UNFINISHED.rename(BUILD)
    remove(REPLACED)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--version", help="such as 1.0.3; default: made from the last commit")
    arguments = parser.parse_args()
    # Godot's output may hold characters that a Windows console cannot show.
    sys.stdout.reconfigure(errors="replace")
    try:
        if sys.platform != "win32":
            raise Problem("This runs only on Windows")
        godot = find_godot()
        check_templates(godot)
        version = arguments.version or find_version()
        export(godot, version)
        try_out()
        replace_last_build()
    except subprocess.TimeoutExpired as error:
        print(f"FAILED\n- gave up after {error.timeout:.0f} seconds on: {' '.join(error.cmd)}")
        return 1
    except subprocess.CalledProcessError as error:
        print(f"FAILED\n- {error}\n{error.stderr}")
        return 1
    except (Problem, OSError) as error:
        print(f"FAILED\n- {error}")
        return 1
    print(f"Exported version {version}. Zip and send this folder: {BUILD}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
