extends "part.gd"
# The host and the guest take up each pose and look at each other.

const WALK_SECONDS := 1.0
# Long enough before a picture is taken for the Shot to be fired, short enough for its Light to last.
const FIRE_BEFORE_PICTURE := 0.05
const HOLD_TRIGGER := 0.1

var players_done := 0


func play() -> void:
	if instance == "host":
		direct()


func direct() -> void:
	while raiders().size() < 2:
		await get_tree().process_frame
	for index in poses.size():
		raider_of("host").position = to_vector(poses[index].host.at)
		raider_of("guest").position = to_vector(poses[index].guest.at)
		await everyone(take_pose.bind(index))
	await everyone(watch_walk)
	everyone(leave)


func everyone(step: Callable) -> void:
	players_done = 0
	step.rpc()
	while players_done < 2:
		await get_tree().process_frame


@rpc("authority", "call_local", "reliable")
func take_pose(index: int) -> void:
	var pose: Dictionary = poses[index][instance]
	aim = Vector2.from_angle(deg_to_rad(pose.aim))
	if pose.get("fires", false):
		get_tree().create_timer(SETTLE_SECONDS - FIRE_BEFORE_PICTURE).timeout.connect(fire_once)
	await get_tree().create_timer(SETTLE_SECONDS).timeout

	var shows := await how_much_other_shows()
	var picture := await screenshot()
	report({
		"pose": poses[index].name,
		"other_shows": shows,
		"brightness": brightness_at(pose.get("points", {}), picture),
		"rules": what_rules_say(),
	})
	done.rpc_id(1)


func fire_once() -> void:
	Input.action_press("fire")
	await get_tree().create_timer(HOLD_TRIGGER).timeout
	Input.action_release("fire")


# The guest looks away while the host walks, then turns around and must see them at once.
@rpc("authority", "call_local", "reliable")
func watch_walk() -> void:
	aim = Vector2.RIGHT
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	var start := other_figure().global_position
	var before := start
	var largest_step := 0.0
	var until := Time.get_ticks_msec() + WALK_SECONDS * 1000
	if instance == "host":
		Input.action_press("move_up")
	while Time.get_ticks_msec() < until:
		await get_tree().process_frame
		var now := other_figure().global_position
		largest_step = maxf(largest_step, before.distance_to(now))
		before = now
	aim = Vector2.DOWN
	var shows := await how_much_other_shows()
	if instance == "host":
		# Keeps walking until the guest has had their look.
		await get_tree().create_timer(SETTLE_SECONDS).timeout
		Input.action_release("move_up")
	report({"walked": start.distance_to(before), "largest_step": largest_step, "shows_at_once": shows})
	done.rpc_id(1)


@rpc("authority", "call_local", "reliable")
func leave() -> void:
	# The guest goes first, so that it does not report a lost connection.
	await get_tree().create_timer(0.5 if instance == "host" else 0.0).timeout
	get_tree().quit()


@rpc("any_peer", "call_local", "reliable")
func done() -> void:
	players_done += 1


func other_figure() -> Node2D:
	return raider_of("guest" if instance == "host" else "host").get_node("Figure")


# What the debug view says of each Raider, line by line; empty for a guest, who has no say in the rules.
func what_rules_say() -> Dictionary:
	var view := game.get_node_or_null("LevelOverseerView")
	if view == null:
		return {}
	return {
		"host": view.Describe(raider_of("host")).split("\n"),
		"guest": view.Describe(raider_of("guest")).split("\n"),
	}


func how_much_other_shows() -> float:
	return await how_much_shows(other_figure())
