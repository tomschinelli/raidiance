"""Finds the errors that an instance of the game logged, for the checks that run it with --verbose."""


def errors_in(lines):
    """The index of each line that logs one."""
    # Godot reports a sound that still plays when the game quits as a leak, which is no fault of the game.
    # Only --verbose names what leaked, so that anything else still counts.
    leaked = [line for line in lines if line.startswith("Resource still in use: ")]
    only_sounds = leaked and all("res://sounds/" in line for line in leaked)
    return [index for index, line in enumerate(lines) if "ERROR" in line
            and not (only_sounds and f"ERROR: {len(leaked)} resources still in use at exit" in line)]
