extends "part.gd"
# Watches a Stalker: whom it notices, when it and its health circle show, and that it blocks a Raider.

const WALK_SECONDS := 1.0
# Enough for a Stalker to notice someone, too few for it to turn or walk away.
const TICKS_TO_NOTICE := 3
# In pixels from a Stalker's middle: on its health circle, at the top where the arc starts, and where a
# circle two thirds full has its gap.
const CIRCLE_ARC_SPOT := Vector2(0, -14)
const CIRCLE_GAP_SPOT := Vector2(-12, -7)
# In pixels, further than a health circle around the whole Stalker would reach.
const AROUND_STALKER := 26
# Out of the way of what the debug view draws around a Sighting.
const ASIDE := Vector2(0, 100)
# In pixels, a bit further than the ring around a Sighting reaches.
const AROUND_SIGHTING := 10


func stalkers_to_keep() -> int:
	return 1


func play() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	var raider := raider_of("host")
	var stalker: Node2D = game.get_node("TestRoom/Stalkers").get_child(0)
	stalker.process_mode = Node.PROCESS_MODE_DISABLED
	# A third of its health gone leaves an arc of two thirds of a circle, with its gap towards the upper left.
	stalker.Hurt(stalker.HealthLeft / 3)
	for pose in poses:
		raider.position = to_vector(pose.raider)
		aim = raider.position.direction_to(to_vector(pose.stalker))
		await get_tree().create_timer(SETTLE_SECONDS).timeout
		stalker.position = to_vector(pose.stalker)
		stalker.Aim = deg_to_rad(pose.aim)
		stalker.process_mode = Node.PROCESS_MODE_INHERIT
		for tick in TICKS_TO_NOTICE:
			await get_tree().physics_frame
		# And a drawn frame, so that the figure is there too.
		await get_tree().process_frame
		stalker.process_mode = Node.PROCESS_MODE_DISABLED
		report({
			"pose": pose.name,
			"state": stalker.State,
			"rules": game.get_node("LevelOverseerView").Describe(stalker).split("\n"),
			"shows": await how_much_shows(stalker.get_node("Figure")),
			"circle_shows": await how_much_shows(stalker.get_node("HealthCircle"), CIRCLE_ARC_SPOT),
			"circle_shows_anywhere": await how_much_shows_around(stalker.get_node("HealthCircle"), AROUND_STALKER),
			"circle_gap_shows": await how_much_shows(stalker.get_node("HealthCircle"), CIRCLE_GAP_SPOT),
		})
	report({"sighting_shows": await sighting_shows(raider, to_vector(poses.back().raider))})
	# The last pose has them face each other in Light, the Stalker to the right. It has to stand
	# right in the Raider's way instead of circling, or they would slide past it.
	raider.position = to_vector(poses.back().raider)
	stalker.position = to_vector(poses.back().stalker)
	stalker.process_mode = Node.PROCESS_MODE_INHERIT
	stalker.set_physics_process(false)
	Input.action_press("move_right")
	await get_tree().create_timer(WALK_SECONDS).timeout
	report({"gap": stalker.position.x - raider.position.x})
	# Godot reports a sound that still plays at exit as leaked, and this one circles without end.
	stalker.free()
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	get_tree().quit()


# Whether the debug view marks this spot, with the Raider aside so that nothing about them is drawn there.
func sighting_shows(raider: Node2D, sighting: Vector2) -> bool:
	raider.position = sighting + ASIDE
	var view: CanvasLayer = game.get_node("LevelOverseerView")
	view.show()
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	var picture := await screenshot()
	view.hide()
	for x in range(-AROUND_SIGHTING, AROUND_SIGHTING + 1):
		for y in range(-AROUND_SIGHTING, AROUND_SIGHTING + 1):
			var color := color_at(picture, sighting + Vector2(x, y))
			if color.r > 0.8 and color.b > 0.8 and color.g < 0.2:
				return true
	return false
