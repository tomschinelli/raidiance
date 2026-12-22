"""Where the host's rules and the picture disagree on the floor, for the parts that compare the two at many spots."""

# In pixels between the spots where the rules are compared with the picture.
SWEEP_SPACING = 12
# Light, Shadow and the view all have soft edges, where the rules have to pick one side.
SOFT_EDGE = 24
# Between the floor in Twilight and the faintest Light, and halfway from hidden to in view.
LOOKS_LIT = 0.022
LOOKS_SEEN = 0.55
# Below this, Twilight makes up too much of a lit spot to tell how far it is dimmed.
TOO_FAINT = 0.04


def disagreements(report, rule):
    """Where the rules and the picture disagree on a rule, away from where it changes."""
    spots = {tuple(spot["at"]): spot for spot in report["spots"]}
    answers = {at: spot[rule] for at, spot in spots.items()}
    if min(list(answers.values()).count(answer) for answer in (True, False)) < 100:
        return [f"too few spots to judge {rule}: {report['pose']}"]
    wrong = [at for at, spot in spots.items()
             if looks(rule, spot) not in (answers[at], None) and not is_at_edge(at, answers)]
    if wrong:
        return [f"the rules and the picture disagree on {rule} at {len(wrong)} of {len(spots)} spots, "
                f"first {wrong[0]}: {report['pose']}"]
    return []


def looks(rule, spot):
    """What the picture says, or None where it cannot tell."""
    unlimited = spot["without_line_of_sight"]
    if rule == "exposed" or unlimited <= LOOKS_LIT:
        return unlimited > LOOKS_LIT
    return None if unlimited < TOO_FAINT else spot["brightness"] / unlimited > LOOKS_SEEN


def is_at_edge(at, answers):
    """Whether the rules give another answer close by."""
    steps = range(-SOFT_EDGE, SOFT_EDGE + 1, SWEEP_SPACING)
    return any(answers.get((at[0] + x, at[1] + y), answers[at]) != answers[at] for x in steps for y in steps)
