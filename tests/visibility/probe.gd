extends Node
# Plays one part in check.py: runs the real game, takes up each pose, and reports what this player's
# screen shows there. The host and the guest look at each other; "alone" looks at walls in the real window;
# "sweeper" compares the rules with the picture all over the Room.

const SETTLE_SECONDS := 0.5
const WALK_SECONDS := 1.0
const GIVE_UP_AFTER := 60.0
const SECOND_PLAYER := 999

var poses: Array = JSON.parse_string(OS.get_environment("PROBE_POSES"))
var part := OS.get_environment("PROBE_PART")
var game: Node
var screen: Viewport
var aim := Vector2.RIGHT
var players_done := 0


func _ready() -> void:
	game = load("res://scenes/game.tscn").instantiate()
	get_tree().create_timer(GIVE_UP_AFTER).timeout.connect(get_tree().quit)
	if part == "alone":
		screen = get_window()
		add_child(game)
		look_at_walls()
		return
	play_in_own_screen()
	if part == "host":
		direct()
	elif part == "sweeper":
		sweep()


func _process(_delta: float) -> void:
	if part == "alone":
		return
	var motion := InputEventMouseMotion.new()
	motion.position = Vector2(screen.size) / 2 + aim * 200
	screen.push_input(motion)


# The main window only listens to the real mouse; this one can be told where the mouse is.
func play_in_own_screen() -> void:
	var own_screen := SubViewport.new()
	own_screen.size = get_window().size
	own_screen.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	own_screen.add_child(game)
	add_child(own_screen)
	screen = own_screen
	var picture := TextureRect.new()
	picture.texture = screen.get_texture()
	add_child(picture)


func look_at_walls() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	var raider := raider_of("host")
	see_in_all_directions(raider)
	for pose in poses:
		raider.position = to_vector(pose.at)
		await get_tree().create_timer(SETTLE_SECONDS).timeout
		var scale_of_stretch := screen.get_stretch_transform().get_scale().x
		report({
			"pose": pose.name,
			"window": [screen.size.x, screen.size.y],
			"stretch": scale_of_stretch,
			"zoom": scale_of_stretch * screen.canvas_transform.get_scale().x,
			"brightness": brightness_at(pose.points, await screenshot()),
			"without_line_of_sight": brightness_at(pose.points, await screenshot_without_cover(raider)),
		})
	get_tree().quit()


# Takes one picture per viewpoint without any Raider, then asks the rules about a second Raider all over it.
func sweep() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	var viewer := raider_of("host")
	var other: Node2D = game.get_node("RaiderSpawner").spawn([SECOND_PLAYER, viewer.position, 1])
	var view := game.get_node("LevelOverseerView")
	viewer.get_node("Figure").hide()
	other.get_node("Figure").hide()
	lay_even_floor()
	for pose in poses:
		viewer.position = to_vector(pose.at)
		aim = Vector2.from_angle(deg_to_rad(pose.aim))
		await get_tree().create_timer(SETTLE_SECONDS).timeout
		var picture := await screenshot()
		var unlimited := await screenshot_without_cover(viewer)
		var spots := []
		for spot in open_spots(pose.spacing):
			if not is_on_screen(picture, spot):
				continue
			other.position = spot
			spots.append({
				"at": [spot.x, spot.y],
				"exposed": view.Describe(other).begins_with("exposed"),
				"seen": not view.Describe(viewer).contains("sees no one"),
				"brightness": color_at(picture, spot).get_luminance(),
				"without_line_of_sight": color_at(unlimited, spot).get_luminance(),
			})
		report({"pose": pose.name, "spots": spots})
	get_tree().quit()


# Brightness tells where Light reaches only on a floor without joints, cracks and rubble.
func lay_even_floor() -> void:
	var room := game.get_node("TestRoom")
	var floor_art: Node2D = room.get_node("Floor")
	var size := Vector2(floor_art.SizeInTiles * 32)
	var even := Polygon2D.new()
	even.color = Color(0.36, 0.38, 0.44)
	even.polygon = PackedVector2Array([Vector2.ZERO, Vector2(size.x, 0), size, Vector2(0, size.y)])
	floor_art.add_sibling(even)
	floor_art.hide()


# Everywhere on the floor that no wall or Light Source is drawn over.
func open_spots(spacing: int) -> Array[Vector2]:
	var room := game.get_node("TestRoom")
	var taken: Array[Rect2] = []
	for wall in room.get_node("Walls").get_children():
		taken.append(Rect2(wall.position, wall.SizeInTiles * 32).grow(1))
	taken.append(Rect2(room.get_node("LightSource").position, Vector2.ZERO).grow(14))
	var spots: Array[Vector2] = []
	var size: Vector2i = room.get_node("Floor").SizeInTiles * 32
	for x in range(0, size.x, spacing):
		for y in range(0, size.y, spacing):
			var spot := Vector2(x, y)
			if not taken.any(func(area: Rect2) -> bool: return area.has_point(spot)):
				spots.append(spot)
	return spots


# Leaves only walls to limit what the Raider sees, so that it does not matter where the real mouse is.
func see_in_all_directions(raider: Node2D) -> void:
	var surface: CanvasItem = raider.get_node("LineOfSight/Eye/Surface")
	surface.material.set_shader_parameter("half_angle", TAU)


func screenshot_without_cover(raider: Node2D) -> Image:
	var cover: CanvasItem = raider.get_node("LineOfSight/Screen/Cover")
	cover.hide()
	var picture := await screenshot()
	cover.show()
	return picture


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
	var pose: Dictionary = poses[index][part]
	aim = Vector2.from_angle(deg_to_rad(pose.aim))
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


# The guest looks away while the host walks, then turns around and must see them at once.
@rpc("authority", "call_local", "reliable")
func watch_walk() -> void:
	aim = Vector2.RIGHT
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	var start := other_figure().global_position
	var before := start
	var largest_step := 0.0
	var until := Time.get_ticks_msec() + WALK_SECONDS * 1000
	if part == "host":
		Input.action_press("move_up")
	while Time.get_ticks_msec() < until:
		await get_tree().process_frame
		var now := other_figure().global_position
		largest_step = maxf(largest_step, before.distance_to(now))
		before = now
	aim = Vector2.DOWN
	var shows := await how_much_other_shows()
	if part == "host":
		# Keeps walking until the guest has had their look.
		await get_tree().create_timer(SETTLE_SECONDS).timeout
		Input.action_release("move_up")
	report({"walked": start.distance_to(before), "largest_step": largest_step, "shows_at_once": shows})
	done.rpc_id(1)


@rpc("authority", "call_local", "reliable")
func leave() -> void:
	# The guest goes first, so that it does not report a lost connection.
	await get_tree().create_timer(0.5 if part == "host" else 0.0).timeout
	get_tree().quit()


@rpc("any_peer", "call_local", "reliable")
func done() -> void:
	players_done += 1


func raiders() -> Array[Node]:
	return game.get_node("Raiders").get_children()


func raider_of(player: String) -> Node2D:
	for raider in raiders():
		if (raider.name == "1") == (player == "host"):
			return raider
	return null


func other_figure() -> Node2D:
	return raider_of("guest" if part == "host" else "host").get_node("Figure")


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
	var figure := other_figure()
	var with_other := await screenshot()
	var spot := figure.global_position
	figure.hide()
	var without_other := await screenshot()
	figure.show()
	return difference(color_at(with_other, spot), color_at(without_other, spot))


func screenshot() -> Image:
	for frame in 3:
		await RenderingServer.frame_post_draw
	return screen.get_texture().get_image()


func brightness_at(points: Dictionary, picture: Image) -> Dictionary:
	var brightness := {}
	for point in points:
		brightness[point] = color_at(picture, to_vector(points[point])).get_luminance()
	return brightness


func color_at(image: Image, world: Vector2) -> Color:
	if not is_on_screen(image, world):
		push_error("%s is not on the screen" % world)
		return Color.MAGENTA
	return image.get_pixelv(pixel_of(world))


func is_on_screen(image: Image, world: Vector2) -> bool:
	return Rect2i(Vector2i.ZERO, image.get_size()).has_point(pixel_of(world))


func pixel_of(world: Vector2) -> Vector2i:
	return Vector2i(screen.get_stretch_transform() * screen.canvas_transform * world)


func difference(a: Color, b: Color) -> float:
	return maxf(absf(a.r - b.r), maxf(absf(a.g - b.g), absf(a.b - b.b)))


func to_vector(pair: Array) -> Vector2:
	return Vector2(pair[0], pair[1])


func report(what: Dictionary) -> void:
	print("PROBE ", JSON.stringify(what))
