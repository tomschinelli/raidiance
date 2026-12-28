extends Node
# What the parts of check.py share: running the real game, looking around in it and judging pictures of it.
# Each part overrides play() and reports what this player's screen shows in each pose.

const SETTLE_SECONDS := 0.5
const GIVE_UP_AFTER := 60.0
# Far outside the Level.
const OUT_OF_SIGHT := Vector2(-5000, -5000)

var poses: Array = JSON.parse_string(OS.get_environment("PROBE_POSES"))
var instance := OS.get_environment("PROBE_INSTANCE")
var game: Node
var screen: Viewport
var aim := Vector2.RIGHT


func _ready() -> void:
	unplug_sticks()
	var main: Node = load("res://scenes/main.tscn").instantiate()
	main.child_entered_tree.connect(prepare)
	get_tree().create_timer(GIVE_UP_AFTER).timeout.connect(get_tree().quit)
	show_game(main)
	play()


# A stick at rest still reports small movements, and Godot then releases what a part holds down with action_press.
func unplug_sticks() -> void:
	for action in InputMap.get_actions():
		for event in InputMap.action_get_events(action):
			if event is InputEventJoypadMotion:
				InputMap.action_erase_event(action, event)


func play() -> void:
	push_error("this part does not play anything")


# How many Stalkers the part needs. The others would come for whoever they see and walk through the pictures.
func stalkers_to_keep() -> int:
	return 0


# The launch options start the game as soon as the main node is there. Its Level has not started yet at this point.
func prepare(shown: Node) -> void:
	if shown.name != "Game":
		return
	game = shown
	for stalker in game.get_node("TestRoom/Stalkers").get_children().slice(stalkers_to_keep()):
		stalker.free()


func _process(_delta: float) -> void:
	var motion := InputEventMouseMotion.new()
	motion.position = Vector2(screen.size) / 2 + aim * 200
	screen.push_input(motion)


# The main window only listens to the real mouse; this one can be told where the mouse is.
func show_game(main: Node) -> void:
	var own_screen := SubViewport.new()
	own_screen.size = get_window().size
	own_screen.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	own_screen.add_child(main)
	add_child(own_screen)
	screen = own_screen
	var picture := TextureRect.new()
	picture.texture = screen.get_texture()
	add_child(picture)


func raiders() -> Array[Node]:
	return game.get_node("Raiders").get_children()


func raider_of(player: String) -> Node2D:
	for raider in raiders():
		if (raider.name == "1") == (player == "host"):
			return raider
	return null


# A Raider without a player, who still stands when the others are Downed, so that the Raid goes on.
func add_someone_out_of_sight() -> void:
	game.get_node("RaiderSpawner").spawn([2, OUT_OF_SIGHT])


# With the red flash of the last Strike over.
func be_downed(raider: Node2D) -> void:
	for strike in 3:
		raider.TakeStrikeOnHost(raider.position + Vector2.RIGHT)
	await get_tree().create_timer(SETTLE_SECONDS + 1.0).timeout


# As an event, so that the game sees the action as just pressed on a whole frame.
func press(action: String, pressed: bool) -> void:
	var event := InputEventAction.new()
	event.action = action
	event.pressed = pressed
	Input.parse_input_event(event)


func largest_difference(a: Image, b: Image, area: Rect2i) -> float:
	var largest := 0.0
	for x in range(area.position.x, area.end.x):
		for y in range(area.position.y, area.end.y):
			largest = maxf(largest, difference(a.get_pixel(x, y), b.get_pixel(x, y)))
	return largest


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


func screenshot_without_cover(raider: Node2D) -> Image:
	var cover: CanvasItem = raider.get_node("PlayerController/LineOfSight/Screen/Cover")
	cover.hide()
	var picture := await screenshot()
	cover.show()
	return picture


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
