"""The only Raider is Downed, which ends the Raid: they read "Party wiped out" over the Level, clear of the word "Downed"."""

from instances import CLEARLY_VISIBLE, INVISIBLE, WINDOW, read_log

INSTANCES = [("wiped_out", WINDOW, (40, 60), [], "--host")]


def problems_in(logs):
    reports, problems = read_log(logs, "wiped_out")
    if len(reports) != 2:
        return [*problems, "the Raider did not finish being Downed"]

    before, after = reports
    if before["shows"] > INVISIBLE:
        problems.append("the result shows while the Raid goes on")
    if after["shows"] < CLEARLY_VISIBLE or after["text"] != "Party wiped out":
        problems.append(f"a wiped-out Party does not read that it is: {after}")
    if abs(after["middle"] - 0.5) > 0.01:
        problems.append(f"the result is not in the middle of the screen, but at {after['middle']}")
    if after["covers_downed"]:
        problems.append("the result covers the word \"Downed\"")
    return problems
