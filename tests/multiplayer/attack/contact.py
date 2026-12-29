"""A Swing stops at the first Enemy it touches, a Stalker or a practice dummy, and everyone sees it stop there. It passes
another Raider. The next one comes from the same side, and the one after a Swing that went through from the other."""

STOPS = {"host": ["Stalker"], "guest": ["SouthEast"], "onlooker": []}
SWINGS = {"host": ["Right", "Right", "Left"], "guest": ["Right", "Right", "Left"], "onlooker": []}
# The body of a Stalker and of a practice dummy.
BODY_RADIUS = 14


def problems_in(seen):
    problems = []
    for part, report in seen.items():
        stops, beside = report["notes"]["stops"], report["notes"]["pixels_beside"]
        if stops != STOPS:
            problems.append(f"{part} saw Swings stop at {stops}, not {STOPS}")
        if report["swings"] != SWINGS:
            problems.append(f"{part} saw Swings from {report['swings']}, not {SWINGS}")
        if any(pixels > BODY_RADIUS for pixels in beside):
            problems.append(f"{part} saw a blade stop {beside} pixels from the middle of the Enemy, so beside it")
    if seen["onlooker"]["notes"]["health"] != 1:
        problems.append("the Swing that passed the onlooker hurt them")
    return problems
