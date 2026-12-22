"""Line of Sight lines up with the walls in a window that is stretched and zoomed."""

from instances import read_log

# How much of its brightness a lit spot keeps under Line of Sight, from 0 to 1.
LOOKS_IN_VIEW = 0.9
LOOKS_HIDDEN = 0.3
CLEARLY_LIT = 0.1
# Large enough for the window to stretch its content and for the camera to zoom in.
SCALED_WINDOW = (1700, 950)
SCALED_ZOOM = 2


def edge_pose(name, at, in_view, hidden):
    return {"name": name, "at": at, "points": {"in view": in_view, "hidden": hidden}}


# Each pair of lit points lies about 5 px to either side of where the pillar at (320, 480) to
# (384, 544) ends the view, so that a mask 8 px (16 on the screen) off gets one of them wrong.
EDGE_POSES = [
    edge_pose("level sight edge", (260, 488), in_view=(430, 460), hidden=(430, 471)),
    edge_pose("upright sight edge", (376, 420), in_view=(403, 580), hidden=(392, 580)),
    # The other edges point at the Raider, so they stay put when the mask is scaled around them.
    edge_pose("far side of the pillar", (260, 488), in_view=(379, 512), hidden=(389, 512)),
    edge_pose("far side of the pillar, from below", (352, 600), in_view=(370, 485), hidden=(370, 475)),
]
INSTANCES = [("alone", SCALED_WINDOW, (40, 60), EDGE_POSES, "--host")]


def problems_in(logs):
    reports, problems = read_log(logs, "alone")
    if len(reports) != len(EDGE_POSES):
        return [*problems, "the scaled window did not finish"]

    for report in reports:
        size, stretch, zoom = report["window"], report["stretch"], report["zoom"]
        if tuple(size) != SCALED_WINDOW or abs(stretch - 1) < 0.1 or abs(zoom - SCALED_ZOOM) > 0.01:
            return [*problems, f"the window was not scaled as intended: {size}, stretch {stretch:.2f}, zoom {zoom:.2f}"]

        for point, unlimited in report["without_line_of_sight"].items():
            where = f"{report['pose']}, {point}"
            if unlimited < CLEARLY_LIT:
                problems.append(f"too dark to judge in the scaled window: {where} ({unlimited:.3f})")
                continue
            kept = report["brightness"][point] / unlimited
            as_expected = kept > LOOKS_IN_VIEW if point == "in view" else kept < LOOKS_HIDDEN
            if not as_expected:
                problems.append(f"looks wrong in the scaled window: {where} (keeps {kept:.2f} of its brightness)")
    return problems
