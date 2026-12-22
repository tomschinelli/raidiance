"""A Raider who is struck sees the red edge and the health bar, without any pixel getting darker."""

from instances import CLEARLY_VISIBLE, WINDOW, read_log

# The most that any pixel may get darker, in the 255 steps of a colour, for the pictures to count as the same.
NOT_DARKER = 0.005
# What the red edge adds to its edge's red, on average: at its strongest, at its weakest and when only faint.
FLASH_RED = 0.2
FLASH_FAR_SIDE_AT_MOST = 0.5
FAINT_RED = 0.05
INSTANCES = [("sufferer", WINDOW, (40, 60), [], "--host")]


def problems_in(logs):
    reports, problems = read_log(logs, "sufferer")
    if len(reports) != 3:
        return [*problems, "the Raider did not finish being struck"]

    full, flash, faint = reports
    for report in reports:
        if report["darkest"] > NOT_DARKER:
            problems.append(f"the health display darkens the view by {report['darkest']:.3f}: {report['pose']}")
        if abs(report["middle"]) > NOT_DARKER:
            problems.append(f"the health display changes the middle of the view: {report['pose']}")
    if not CLEARLY_VISIBLE / 4 < full["bar"] < CLEARLY_VISIBLE * 2:
        problems.append(f"the bar should be there but dim at full health ({full['bar']:.3f})")
    if flash["bar"] <= full["bar"]:
        problems.append("the bar should show more clearly once hurt")
    if any(red > NOT_DARKER for red in full["edges"].values()):
        problems.append(f"the edge should not be red at full health: {full['edges']}")

    towards, away = flash["edges"]["right"], flash["edges"]["left"]
    if towards < FLASH_RED:
        problems.append(f"the edge hardly flashes towards the Strike ({towards:.3f})")
    if away > towards * FLASH_FAR_SIDE_AT_MOST:
        problems.append(f"the edge should flash less on the far side: {flash['edges']}")
    if any(red < FAINT_RED or red > towards for red in faint["edges"].values()):
        problems.append(f"the edge should be faintly red all round in the last third: {faint['edges']}")
    return problems
