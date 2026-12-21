"""Pushes the current branch and waits until the checks of exactly that commit have finished on GitHub.

If one fails, it prints the end of what the failed steps said and downloads the logs they uploaded.
Checks run only for a branch with a PR, so open that first; running this again pushes nothing twice.
Anything else on the command line goes to `git push`, such as --force-with-lease after a rebase.
"""

import argparse
import json
import subprocess
import sys
import tempfile
import time

APPEARS_WITHIN_SECONDS = 90
FINISHES_WITHIN_SECONDS = 900
SECONDS_BETWEEN_LOOKS = 5
FAILED_LINES = 40


def run(*command, check=True):
    return subprocess.run(command, capture_output=True, text=True, encoding="utf-8", errors="replace", check=check)


def wait_for_runs(commit):
    """The finished runs for this commit, or None if they do not appear or finish in time."""
    started = time.monotonic()
    while True:
        runs = json.loads(run("gh", "run", "list", "--commit", commit, "--event", "pull_request",
                              "--json", "databaseId,status,conclusion,url").stdout)
        if runs and all(each["status"] == "completed" for each in runs):
            return runs
        if time.monotonic() - started > (FINISHES_WITHIN_SECONDS if runs else APPEARS_WITHIN_SECONDS):
            return None
        time.sleep(SECONDS_BETWEEN_LOOKS)


def show_failure(failed):
    number = str(failed["databaseId"])
    print(f"FAILED ({failed['conclusion']}): {failed['url']}")
    # Each line starts with the job, the step and a time.
    lines = [line.split("\t")[-1].partition(" ")[2]
             for line in run("gh", "run", "view", number, "--log-failed", check=False).stdout.splitlines()]
    print(*lines[-FAILED_LINES:], sep="\n")
    logs = tempfile.mkdtemp(prefix="raidiance-ci-")
    if run("gh", "run", "download", number, "--dir", logs, check=False).returncode == 0:
        print(f"Logs: {logs}")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    _, push_options = parser.parse_known_args()
    # CI's output may hold characters that a Windows console cannot show.
    sys.stdout.reconfigure(errors="replace")

    branch = run("git", "branch", "--show-current").stdout.strip()
    if branch in ("", "main"):
        print("Switch to a branch first: main changes only through a PR.")
        return 1
    if subprocess.run(["git", "push", "--quiet", "--set-upstream", *push_options, "origin", branch]).returncode != 0:
        return 1
    if not json.loads(run("gh", "pr", "list", "--head", branch, "--json", "number").stdout):
        print("Pushed, but nothing checks it yet: open a PR and run this again.")
        return 1

    commit = run("git", "rev-parse", "HEAD").stdout.strip()
    runs = wait_for_runs(commit)
    if runs is None:
        print(f"The checks of {commit[:7]} did not appear or finish in time. A PR with conflicts gets none.")
        return 1
    failed = [each for each in runs if each["conclusion"] != "success"]
    for each in failed:
        show_failure(each)
    if not failed:
        print(f"The checks of {commit[:7]} passed.")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
