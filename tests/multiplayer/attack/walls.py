"""A wall protects from a Swing: the host's passes a practice dummy behind one, and the guest's passes a Stalker behind one
and then stops at a Stalker in front of it."""

STOPS = {"host": [], "guest": ["NorthWest"], "onlooker": []}


def problems_in(seen):
    return [f"{part} saw Swings stop at {report['notes']['stops']}, not {STOPS}"
            for part, report in seen.items() if report["notes"]["stops"] != STOPS]
