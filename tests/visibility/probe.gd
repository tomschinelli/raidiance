extends Node
# Plays one part in check.py: runs the real game, takes up each pose, and reports what this player's
# screen shows there. The host and the guest look at each other; "alone" looks at walls in the real window;
# "watcher" watches a Stalker;
# "sufferer" is struck and compares its picture with and without the health display;
# "sweeper" compares the rules with the picture all over the Room; "volley" does the same while five
# Raiders fire at once; "photographer" saves a picture of one spot.

const SETTLE_SECONDS := 0.5
const WALK_SECONDS := 1.0
const GIVE_UP_AFTER := 60.0
const SECOND_PLAYER := 999
# Long enough before a picture is taken for the Shot to be fired, short enough for its Light to last.
const FIRE_BEFORE_PICTURE := 0.05
const HOLD_TRIGGER := 0.1
const VOLLEY_SECONDS := 1.0
const VOLLEY_PICTURES := 3
const BETWEEN_VOLLEY_PICTURES := 0.2
const FIRING := 4
# Where "sufferer" stands, in the Light, where a mix of red would darken, and how far from it the Strikes come, towards the right.
const SUFFERING_AT := Vector2(512, 420)
const STRIKE_FROM := Vector2(300, 0)
# In pixels of the window: how thick the edge is where its redness is measured, and that of the bar.
const EDGE_STRIP := 10
const BAR_AREA := Rect2i(10, 618, 110, 20)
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
# In pixels of the window, which a close-up enlarges to four times their size.
const CLOSE_UP := Vector2i(320, 180)

var poses: Array = JSON.parse_string(OS.get_environment("PROBE_POSES"))
var part := OS.get_environment("PROBE_PART")
var game: Node
var screen: Viewport
var aim := Vector2.RIGHT
var players_done := 0


func _ready() -> void:
	var main: Node = load("res://scenes/main.tscn").instantiate()
	main.child_entered_tree.connect(prepare)
	get_tree().create_timer(GIVE_UP_AFTER).timeout.connect(get_tree().quit)
	if part == "alone":
		screen = get_window()
		add_child(main)
		look_at_walls()
		return
	play_in_own_screen(main)
	if part == "host":
		direct()
	elif part == "watcher":
		watch_stalker()
	elif part == "sufferer":
		suffer()
	elif part == "sweeper":
		sweep()
	elif part == "volley":
		volley()
	elif part == "photographer":
		photograph()


# The launch options start the game as soon as the main node is there. Its Level has not started yet at this point.
func prepare(shown: Node) -> void:
	if shown.name != "Game":
		return
	game = shown
	if part == "watcher" or part == "photographer" and poses[0].stalker:
		keep_stalkers(1)
	elif part != "photographer":
		keep_stalkers(0)


func _process(_delta: float) -> void:
	if part == "alone":
		return
	var motion := InputEventMouseMotion.new()
	motion.position = Vector2(screen.size) / 2 + aim * 200
	screen.push_input(motion)


# The main window only listens to the real mouse; this one can be told where the mouse is.
func play_in_own_screen(main: Node) -> void:
	var own_screen := SubViewport.new()
	own_screen.size = get_window().size
	own_screen.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	own_screen.add_child(main)
	add_child(own_screen)
	screen = own_screen
	var picture := TextureRect.new()
	picture.texture = screen.get_texture()
	add_child(picture)


# The others would come for whoever they see and walk through the pictures.
func keep_stalkers(count: int) -> void:
	for stalker in game.get_node("TestRoom/Stalkers").get_children().slice(count):
		stalker.free()


func watch_stalker() -> void:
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
		if pose.carries:
			var portable: Node2D = game.get_node("TestRoom/LightSources/Portable")
			# Its picture and the prompt would be in the way of the floor.
			portable.get_node("Sprite").hide()
			viewer.get_node("UsePrompt").hide()
			portable.Use(viewer)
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
				"seen": view.Describe(viewer).contains(str(other.name)),
				"brightness": color_at(picture, spot).get_luminance(),
				"without_line_of_sight": color_at(unlimited, spot).get_luminance(),
			})
		report({"pose": pose.name, "spots": spots, "viewer_exposed": view.Describe(viewer).begins_with("exposed")})
	get_tree().quit()


# With and without the health display, at full health, just after a Strike, and in the last third once the
# flash is over, and what it adds each time, which must never be less than nothing. The game stands still
# for each pair of pictures, because even a still room has Light that stirs a little.
func suffer() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	process_mode = Node.PROCESS_MODE_ALWAYS
	game.process_mode = Node.PROCESS_MODE_PAUSABLE
	var raider := raider_of("host")
	raider.position = SUFFERING_AT
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	var hud: CanvasLayer = raider.get_node("HealthHud")
	report(await added_by("full", hud))
	raider.TakeStrike(SUFFERING_AT + STRIKE_FROM)
	await get_tree().process_frame
	report(await added_by("flash", hud))
	raider.TakeStrike(SUFFERING_AT + STRIKE_FROM)
	await get_tree().create_timer(SETTLE_SECONDS + 1.0).timeout
	report(await added_by("faint", hud))
	get_tree().quit()


# How much redder each edge is, and how much the bar and the middle of the screen change, with the largest
# amount that any pixel got darker.
func added_by(pose: String, hud: CanvasLayer) -> Dictionary:
	get_tree().paused = true
	hud.hide()
	var plain := await screenshot()
	hud.show()
	var picture := await screenshot()
	get_tree().paused = false
	picture.convert(Image.FORMAT_RGB8)
	plain.convert(Image.FORMAT_RGB8)
	var size := picture.get_size()
	var darkest := 0
	var edges := {"left": 0.0, "right": 0.0, "up": 0.0, "down": 0.0}
	var strips := {
		"left": Rect2i(0, 0, EDGE_STRIP, size.y), "right": Rect2i(size.x - EDGE_STRIP, 0, EDGE_STRIP, size.y),
		"up": Rect2i(0, 0, size.x, EDGE_STRIP), "down": Rect2i(0, size.y - EDGE_STRIP, size.x, EDGE_STRIP),
	}
	for edge in strips:
		edges[edge] = mean_red_added(picture, plain, strips[edge])
	var middle := Rect2i(size / 4, size / 2)
	for x in size.x:
		for y in size.y:
			var now := picture.get_pixel(x, y)
			var before := plain.get_pixel(x, y)
			darkest = maxi(darkest, roundi(255 * maxf(before.r - now.r, maxf(before.g - now.g, before.b - now.b))))
	return {
		"pose": pose,
		"darkest": darkest / 255.0,
		"edges": edges,
		"bar": mean_red_added(picture, plain, BAR_AREA),
		"middle": mean_red_added(picture, plain, middle),
	}


func mean_red_added(picture: Image, plain: Image, area: Rect2i) -> float:
	var total := 0.0
	for x in range(area.position.x, area.end.x):
		for y in range(area.position.y, area.end.y):
			total += picture.get_pixel(x, y).r - plain.get_pixel(x, y).r
	return total / (area.size.x * area.size.y)


# Stands at one spot, looks at a Stalker and presses an action if asked to, and saves what the screen shows there.
func photograph() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	var pose: Dictionary = poses[0]
	var middle := to_vector(pose.at)
	raider_of("host").position = middle
	if pose.stalker:
		var stalker: Node2D = game.get_node("TestRoom/Stalkers").get_child(0)
		# It decides nothing, so it stays and keeps facing the same way, but its figure still follows it.
		stalker.set_physics_process(false)
		aim = middle.direction_to(to_vector(pose.stalker))
		middle = to_vector(pose.stalker)
		stalker.position = middle
		stalker.Aim = deg_to_rad(pose.stalker[2])
		stalker.Hurt(stalker.HealthLeft * (1 - pose.health))
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	if pose.press:
		# As an event, so that the game sees the action as just pressed on a whole frame.
		press(pose.press, true)
		await get_tree().create_timer(HOLD_TRIGGER).timeout
		press(pose.press, false)
		await get_tree().create_timer(SETTLE_SECONDS).timeout
	var picture := await screenshot()
	if pose.close_up:
		picture = close_up_of(picture, middle)
	picture.save_png(pose.out)
	get_tree().quit()


func close_up_of(picture: Image, world: Vector2) -> Image:
	var most := picture.get_size() - CLOSE_UP
	var corner := (pixel_of(world) - CLOSE_UP / 2).clamp(Vector2i.ZERO, most)
	var part_of_it := picture.get_region(Rect2i(corner, CLOSE_UP))
	part_of_it.resize(CLOSE_UP.x * 4, CLOSE_UP.y * 4, Image.INTERPOLATE_NEAREST)
	return part_of_it


func press(action: String, pressed: bool) -> void:
	var event := InputEventAction.new()
	event.action = action
	event.pressed = pressed
	Input.parse_input_event(event)


# Brightness tells where Light reaches only on a floor without joints, cracks and rubble. It is laid in
# pieces as large as the real floor's, because Godot lights each piece with only so many Lights.
func lay_even_floor() -> void:
	var room := game.get_node("TestRoom")
	var floor_art: Node2D = room.get_node("Floor")
	var piece := float(floor_art.get_child(0).rendering_quadrant_size * 32)
	var size := Vector2(floor_art.SizeInTiles * 32)
	for x in range(0, size.x, piece):
		for y in range(0, size.y, piece):
			var even := Polygon2D.new()
			even.color = Color(0.36, 0.38, 0.44)
			var corner := Vector2(x, y)
			var far := (corner + Vector2(piece, piece)).min(size)
			even.polygon = PackedVector2Array([corner, Vector2(far.x, y), far, Vector2(x, far.y)])
			floor_art.add_sibling(even)
	floor_art.hide()
	# Nor do the dummies belong on it, with their writing.
	for dummy in room.get_node("Dummies").get_children():
		dummy.hide()
		dummy.get_node("Writing").hide()


# Everywhere on the floor that no wall or Light Source is drawn over.
func open_spots(spacing: int, within := Rect2(-1e9, -1e9, 2e9, 2e9)) -> Array[Vector2]:
	var room := game.get_node("TestRoom")
	var taken: Array[Rect2] = []
	for wall in room.get_node("Walls").get_children():
		taken.append(Rect2(wall.position, wall.SizeInTiles * 32).grow(1))
	for light in room.get_node("LightSources").get_children():
		if light.get_node("Sprite").visible:
			taken.append(Rect2(light.position, Vector2.ZERO).grow(14))
	var spots: Array[Vector2] = []
	var size: Vector2i = room.get_node("Floor").SizeInTiles * 32
	for x in range(0, size.x, spacing):
		for y in range(0, size.y, spacing):
			var spot := Vector2(x, y)
			if within.has_point(spot) and not taken.any(func(area: Rect2) -> bool: return area.has_point(spot)):
				spots.append(spot)
	return spots


# Five Raiders stand in a column in the dark and fire at the same wall. Every so often everything stops, and
# the picture must show Light wherever the rules say someone would be exposed: Godot leaves out any Light
# beyond the most it can draw on one piece of floor or wall.
func volley() -> void:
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
	raider_of("host").get_node("Crosshair").hide()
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
			shooter.get_node("Gun").Hold(true, 0.0)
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
	return await how_much_shows(other_figure())


func how_much_shows(figure: CanvasItem, offset := Vector2.ZERO) -> float:
	return await how_much_shows_at([figure.global_position + offset], figure)


# At the spot where it shows the most, so that not even a sliver goes unnoticed.
func how_much_shows_around(figure: CanvasItem, distance: int) -> float:
	var spots := []
	for x in range(-distance, distance + 1):
		for y in range(-distance, distance + 1):
			spots.append(figure.global_position + Vector2(x, y))
	return await how_much_shows_at(spots, figure)


func how_much_shows_at(spots: Array, figure: CanvasItem) -> float:
	var with_figure := await screenshot()
	var was_visible := figure.visible
	figure.hide()
	var without_figure := await screenshot()
	figure.visible = was_visible
	return spots.map(func(spot: Vector2) -> float:
		return difference(color_at(with_figure, spot), color_at(without_figure, spot))).max()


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
