extends Node
# Runs the real game for one part in a session of check.py, without launch options unless the part has them. It clicks
# and presses keys like a player, and reports what this player sees. The probes that extend it say what each part does.

var part := OS.get_environment("PROBE_PART")
var main: Node
var screen: SubViewport


func _ready() -> void:
	# The main window only listens to the real mouse; this one can be told what the player does.
	screen = SubViewport.new()
	screen.size = get_window().size
	main = load("res://scenes/main.tscn").instantiate()
	screen.add_child(main)
	get_tree().create_timer(float(OS.get_environment("PROBE_GIVE_UP_AFTER"))).timeout.connect(give_up)
	await before_start()
	add_child(screen)
	await play()
	get_tree().quit()


# Before the game starts, for a part whose launch options would do something too early.
func before_start() -> void:
	pass


# What this part does. The game quits after it.
func play() -> void:
	pass


func host_a_raid(number: int, party_size: int) -> void:
	await click("Host")
	await click("RouterQuestion/Buttons/No")
	mark("hosting_%d" % number)
	for count in range(1, party_size + 1):
		await until(func() -> bool: return names().size() >= count)
		report("lobby %d of %d" % [number, count])
	await click("Start")
	await until(func() -> bool: return raiders() == party_size)


# For the host only. Else they could wipe out the Party, which ends the Raid.
func keep_stalkers_still() -> void:
	for each in current().get_node("TestRoom/Stalkers").get_children():
		each.set_physics_process(false)


func join_a_raid(number: int, party_size: int) -> void:
	await marked("hosting_%d" % number)
	await join()
	await until(func() -> bool: return raiders() == party_size)


func join() -> void:
	await until(func() -> bool: return current().name == "MainMenu")
	var address: LineEdit = current().get_node("Middle/Rows/Joining/Address")
	address.text = "127.0.0.1"
	address.text_changed.emit(address.text)
	await click("Joining/Join")


func press_escape() -> void:
	press_key(KEY_ESCAPE)


func press_key(code: Key) -> void:
	for pressed in [true, false]:
		var key := InputEventKey.new()
		key.keycode = code
		key.physical_keycode = code
		key.pressed = pressed
		screen.push_input(key)


# Moves the mouse onto the button and clicks it, once it is there.
func click(path: String) -> void:
	await until(func() -> bool: return button_shows(path))
	# Containers place their children a frame after they show.
	await frames(2)
	var at: Vector2 = button(path).get_global_rect().get_center()
	for pressed in [true, false]:
		var mouse := InputEventMouseButton.new()
		mouse.button_index = MOUSE_BUTTON_LEFT
		mouse.button_mask = MOUSE_BUTTON_MASK_LEFT if pressed else 0
		mouse.pressed = pressed
		mouse.position = at
		# The game asks Input whether the trigger is held, which events in this screen do not reach.
		if pressed:
			Input.action_press("fire")
		else:
			Input.action_release("fire")
		screen.push_input(mouse)
		await frames(5)


func button(path: String) -> Button:
	var rows := current().find_child("Rows", true, false)
	return rows.get_node_or_null(path) as Button if rows != null else null


func button_shows(path: String) -> bool:
	var found := button(path)
	return found != null and found.is_visible_in_tree() and not found.disabled


func message() -> String:
	var shown: Label = current().get_node("Middle/Rows/Message")
	return shown.text if shown.is_visible_in_tree() else ""


func current() -> Node:
	return main.get_child(-1)


func names() -> Array:
	if current().name != "Lobby":
		return []
	return Array(current().get_node("Middle/Rows/List/Names").text.split("\n", false))


func raiders() -> int:
	return current().get_node("Raiders").get_child_count() if current().name == "Game" else 0


func own_raider() -> Node2D:
	if main == null or current().name != "Game":
		return null
	return current().get_node_or_null("Raiders/%d" % screen.multiplayer.get_unique_id())


func report_back() -> void:
	await until(func() -> bool: return current().name == "Lobby")
	report("back", {"names": names(), "message": message(), "may_start": button_shows("Start"),
			"pointer": Input.mouse_mode == Input.MOUSE_MODE_VISIBLE})


func report_level(what: String, game: Node) -> void:
	var places := func(parent: String) -> Array:
		return game.get_node(parent).get_children().map(
				func(someone: Node2D) -> Array: return [someone.position.x, someone.position.y])
	report(what, {"raiders": places.call("Raiders"), "stalkers": places.call("TestRoom/Stalkers")})


func report(what: String, seen: Dictionary = {}) -> void:
	seen.what = what
	print("PROBE ", JSON.stringify(seen))


func until(condition: Callable) -> void:
	while not condition.call():
		await get_tree().process_frame


func frames(count: int) -> void:
	for frame in count:
		await get_tree().process_frame


func seconds(time: float) -> void:
	await get_tree().create_timer(time).timeout


func mark(what: String) -> void:
	FileAccess.open(marker(what), FileAccess.WRITE).close()


func is_marked(what: String) -> bool:
	return FileAccess.file_exists(marker(what))


func marked(what: String) -> void:
	await until(func() -> bool: return is_marked(what))


func marker(what: String) -> String:
	return OS.get_environment("PROBE_MARKERS").path_join(what)


func give_up() -> void:
	report("gave up", {"screen": current().name})
	get_tree().quit()
