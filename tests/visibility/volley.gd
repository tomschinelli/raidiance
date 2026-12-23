extends "floor.gd"
# Compares the rules with the picture while five Raiders fire at once.

const VOLLEY_SECONDS := 1.0
const VOLLEY_PICTURES := 3
const BETWEEN_VOLLEY_PICTURES := 0.2
const FIRING := 4


# Five Raiders stand in a column in the dark and fire at the same wall. Every so often everything stops, and
# the picture must show Light wherever the rules say someone would be exposed: Godot leaves out any Light
# beyond the most it can draw on one piece of floor or wall.
func play() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	# The probe goes on while the game is paused.
	process_mode = Node.PROCESS_MODE_ALWAYS
	game.process_mode = Node.PROCESS_MODE_PAUSABLE
	var shooters: Array[Node2D] = [raider_of("host")]
	for number in FIRING:
		shooters.append(game.get_node("RaiderSpawner").spawn([SECOND_PLAYER + 1 + number, Vector2.ZERO, number + 1]))
	var spotter: Node2D = game.get_node("RaiderSpawner").spawn([SECOND_PLAYER, Vector2.ZERO, 0])
	var view := game.get_node("LevelOverseerView")
	for raider in raiders():
		raider.get_node("Figure").hide()
	raider_of("host").get_node("OwnPlayer/Crosshair").hide()
	lay_even_floor()

	var pose: Dictionary = poses[0]
	spotter.position = to_vector(pose.parked)
	for index in shooters.size():
		shooters[index].position = to_vector(pose.at) + Vector2(0, pose.apart * index)
	aim = Vector2.RIGHT
	await get_tree().create_timer(SETTLE_SECONDS).timeout

	Input.action_press("fire")
	var hold_triggers := func() -> void:
		for shooter in shooters.slice(1):
			# Their players are not here to steer them, so the trigger is held for them; they aim right.
			shooter.get_node("Weapon").Hold(true, 0.0)
	get_tree().physics_frame.connect(hold_triggers)
	await get_tree().create_timer(VOLLEY_SECONDS).timeout
	var area := Rect2(to_vector(pose.area[0]), to_vector(pose.area[1]) - to_vector(pose.area[0]))
	for picture_number in VOLLEY_PICTURES:
		get_tree().paused = true
		var picture := await screenshot_without_cover(raider_of("host"))
		var spots := []
		for spot in open_spots(pose.spacing, area):
			spotter.position = spot
			spots.append({
				"at": [spot.x, spot.y],
				"exposed": view.Describe(spotter).begins_with("exposed"),
				"without_line_of_sight": color_at(picture, spot).get_luminance(),
			})
		spotter.position = to_vector(pose.parked)
		report({"pose": "%s, picture %d" % [pose.name, picture_number + 1], "spots": spots,
			"weapon_lights": weapon_lights()})
		get_tree().paused = false
		await get_tree().create_timer(BETWEEN_VOLLEY_PICTURES).timeout
	Input.action_release("fire")
	get_tree().physics_frame.disconnect(hold_triggers)
	# Godot reports a sound that still plays at exit as leaked.
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	get_tree().quit()


func weapon_lights() -> int:
	var placed: Node = game.get_node("TestRoom/LightSources")
	return get_tree().get_nodes_in_group("light_sources").filter(
		func(light: Node) -> bool: return not placed.is_ancestor_of(light)).size()
