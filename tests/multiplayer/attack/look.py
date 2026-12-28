"""Everyone sees a crescent behind each blade, which stays on the spot and goes away, and hears each Swing once."""

SIDES = ["Right", "Left"]


def problems_in(seen):
    return [f"{part} {problem}" for part, report in seen.items() for problem in problems_of(report["notes"])]


def problems_of(notes):
    sides = [swing["from"] for swing in notes["seen"]]
    if sides != SIDES:
        yield f"saw the crescents begin at {sides}, not {SIDES}"
    if not all(swing["hangs"] for swing in notes["seen"]):
        yield "saw no crescent after the Swing"
    if any(swing["crescent_moved"] > 1 for swing in notes["seen"]):
        yield f"saw a crescent move: {notes['seen']}"
    if notes["sound_starts"] != len(SIDES):
        yield f"heard {notes['sound_starts']} Swings, not {len(SIDES)}"
