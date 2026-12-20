extends Node
# Plays the host or the guest in check.py: runs the real game, takes up each pose, and reports
# what this player's screen shows there.

const SETTLE_SECONDS := 0.5
const WALK_SECONDS := 1.0
const GIVE_UP_AFTER := 60.0

var poses: Array = JSON.parse_string(OS.get_environment("PROBE_POSES"))
var part := OS.get_environment("PROBE_PART")
var game: Node
# The main window only listens to the real mouse; this one can be told where the mouse is.
var screen := SubViewport.new()
var aim := Vector2.RIGHT
var players_done := 0


func _ready() -> void:
	game = load("res://scenes/game.tscn").instantiate()
	screen.size = get_window().size
	screen.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	screen.add_child(game)
	add_child(screen)
	var picture := TextureRect.new()
	picture.texture = screen.get_texture()
	add_child(picture)
	get_tree().create_timer(GIVE_UP_AFTER).timeout.connect(get_tree().quit)
	if part == "host":
		direct()


func _process(_delta: float) -> void:
	var motion := InputEventMouseMotion.new()
	motion.position = Vector2(screen.size) / 2 + aim * 200
	screen.push_input(motion)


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
	var brightness := {}
	for point in pose.get("points", {}):
		brightness[point] = color_at(picture, to_vector(pose.points[point])).get_luminance()
	report({
		"pose": poses[index].name,
		"other_shows": shows,
		"brightness": brightness,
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


func color_at(image: Image, world: Vector2) -> Color:
	var pixel := Vector2i(screen.canvas_transform * world)
	if not Rect2i(Vector2i.ZERO, image.get_size()).has_point(pixel):
		push_error("%s is not on the screen" % world)
		return Color.MAGENTA
	return image.get_pixelv(pixel)


func difference(a: Color, b: Color) -> float:
	return maxf(absf(a.r - b.r), maxf(absf(a.g - b.g), absf(a.b - b.b)))


func to_vector(pair: Array) -> Vector2:
	return Vector2(pair[0], pair[1])


func report(what: Dictionary) -> void:
	print("PROBE ", JSON.stringify(what))
