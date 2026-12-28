"""Nobody attacks with Full Hands, while Reviving or while Downed: a click does nothing, the host passes nothing on, and
a Swing under way ends."""


def problems_in(seen):
    # One before the state and one after it, and none during it.
    problems = [f"{part} saw {len(sides)} Swings of {attacker}, not 2"
                for part, report in seen.items() for attacker, sides in report["swings"].items()
                if len(sides) != 2]
    problems += [f"the Swing of {part} went on in a state in which nobody attacks"
                 for part, report in seen.items() if not report["notes"]["cut_short"]]
    problems += [f"{part} got a Swing or a contact from one who cannot attack: {note}"
                 for part, report in seen.items() for note in report["notes"]
                 if note.startswith(("refused_but_seen", "late_contact"))]
    return problems + [f"{part} could not attack again after the state ended"
                       for part, report in seen.items() if not report["notes"]["at_once"]]
