"""A Downed Raider sees washed-out colours that are no darker and the word "Downed", and can still look around."""

from instances import CLEARLY_VISIBLE, INVISIBLE, WINDOW, read_log

# The most colour that may be left, as a share of what a standing Raider sees.
WASHED_OUT = 0.3
# The Light stirs a little between two pictures.
AS_BRIGHT_WITHIN = 0.1
# How much brighter the floor in front of them is than the same floor behind them.
IN_FRONT_BRIGHTER_TIMES = 2
INSTANCES = [("downed", WINDOW, (40, 60), [], "--host")]


def problems_in(logs):
    reports, problems = read_log(logs, "downed")
    if len(reports) != 3:
        return [*problems, "the Raider did not finish being Downed"]

    standing, downed, turned = reports
    before, after = standing["right"], downed["right"]
    if after["colour"] > before["colour"] * WASHED_OUT:
        problems.append(f"the colours should be washed out: {before['colour']:.3f}, then {after['colour']:.3f}")
    if abs(after["brightness"] - before["brightness"]) > before["brightness"] * AS_BRIGHT_WITHIN:
        problems.append(f"being Downed changes how bright it is: {before['brightness']:.3f}, then {after['brightness']:.3f}")
    if standing["word"] > INVISIBLE:
        problems.append("a standing Raider reads that they are Downed")
    if downed["word"] < CLEARLY_VISIBLE:
        problems.append("a Downed Raider does not read that they are")
    if turned["left"]["brightness"] < downed["left"]["brightness"] * IN_FRONT_BRIGHTER_TIMES:
        problems.append("a Downed Raider cannot look around")
    return problems
