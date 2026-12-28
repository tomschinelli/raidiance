extends "part.gd"
# The host and the guest take up each pose and look at each other.

const WALK_SECONDS := 1.0
# From the middle of a Raider who aims to the right: the front of the hilt and its outline. The metal alone is as dark
# as the floor in Darkness.
const HILT := Rect2i(9, 9, 10, 10)
# Past the whole Light of a Swing, which is out half a second after the click.
const AFTER_THE_SWING_SECONDS := 1.0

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
		var take: Callable = take_attack_pose if poses[index].has("attacker") else take_pose
		await everyone(take.bind(index))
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
	await get_tree().create_timer(SETTLE_SECONDS).timeout

	var shows := await how_much_other_shows()
	var picture := await screenshot()
	report({
		"pose": poses[index].name,
		"other_shows": shows,
		"other_sword_shows": await how_much_sword_shows("guest" if instance == "host" else "host", poses[index]),
		"own_sword_shows": await how_much_sword_shows(instance, poses[index]),
		"brightness": brightness_at(pose.get("points", {}), picture),
		"rules": what_rules_say(),
	})
	done.rpc_id(1)


# One of the two clicks, and both look while the Light of the Swing is on and again once it is out.
@rpc("authority", "call_local", "reliable")
func take_attack_pose(index: int) -> void:
	var pose: Dictionary = poses[index]
	aim = Vector2.from_angle(deg_to_rad(pose[instance].aim))
	await get_tree().create_timer(SETTLE_SECONDS).timeout

	if instance == pose.attacker:
		press("attack", true)
		await get_tree().process_frame
		press("attack", false)
	var sword: Node = raider_of(pose.attacker).find_child("Weapon", true, false)
	while sword.ShownSide == "":
		await get_tree().process_frame
	var rules := what_rules_say()
	var shows := await how_much_body_shows()
	await get_tree().create_timer(AFTER_THE_SWING_SECONDS).timeout
	report({
		"pose": pose.name,
		"other_shows": shows,
		"other_shows_afterwards": await how_much_body_shows(),
		"rules": rules,
		"rules_afterwards": what_rules_say(),
	})
	done.rpc_id(1)


# The host walks out from behind the pillar, and the guest must see them as soon as they are past it.
@rpc("authority", "call_local", "reliable")
func watch_walk() -> void:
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


func how_much_sword_shows(player: String, pose: Dictionary) -> float:
	var raider := raider_of(player)
	var sword: Node2D = raider.find_child("Weapon", true, false)
	if sword == null:
		return 0.0
	var spots := []
	for x in range(HILT.position.x, HILT.end.x):
		for y in range(HILT.position.y, HILT.end.y):
			spots.append(raider.get_node("Figure").global_position + Vector2(x, y).rotated(deg_to_rad(pose[player].aim)))
	return await how_much_shows_at(spots, sword)


func how_much_other_shows() -> float:
	return await how_much_shows(other_figure())


# Without hiding the Weapon, whose Light would go out with it.
func how_much_body_shows() -> float:
	var figure := other_figure()
	var pictures := [figure.get_node("Legs"), figure.get_node("UpperBody")]
	var with_body := await screenshot()
	for picture in pictures:
		picture.self_modulate.a = 0.0
	var without_body := await screenshot()
	for picture in pictures:
		picture.self_modulate.a = 1.0
	return difference(color_at(with_body, figure.global_position), color_at(without_body, figure.global_position))
