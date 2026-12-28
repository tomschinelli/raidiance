"""One click is one Swing, for the host and for whoever joined, and everyone sees each of them once."""

# Each time from the other side. The onlooker only gets to attack once.
SWINGS = {"host": ["Right", "Left"], "guest": ["Right", "Left"], "onlooker": ["Right"]}


def problems_in(seen):
    problems = [f"{part} saw the Swings of {attacker} come from {report['swings'][attacker]}, not {sides}"
                for part, report in seen.items() for attacker, sides in SWINGS.items()
                if report["swings"][attacker] != sides]
    return problems + [f"{part} did not see their own Swing in the frame of the click"
                       for part, report in seen.items() if not report["notes"]["at_once"]]
