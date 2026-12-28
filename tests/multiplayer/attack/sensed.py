"""A Stalker Senses the Swing of someone who joined, also through a wall."""


def problems_in(seen):
    return [] if seen["host"]["notes"]["sensed"] else ["the Stalker did not Sense the Swing"]
