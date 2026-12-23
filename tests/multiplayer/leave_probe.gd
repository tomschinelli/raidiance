extends Node
# Plays one part in leave.py: runs the real game without launch options unless the part has them, clicks and presses
# keys like a player, and reports what this player sees.

# Long enough for what the host decides to reach everyone, also with few frames per second.
const PAUSE := 1.0
const GIVE_UP_AFTER := 40.0

var part := OS.get_environment("PROBE_PART")
var main: Node
var screen: SubViewport
var shots := 0
var watched_guns := {}


func _ready() -> void:
	# The main window only listens to the real mouse; this one can be told what the player does.
	screen = SubViewport.new()
	screen.size = get_window().size
	main = load("res://scenes/main.tscn").instantiate()
	screen.add_child(main)
	add_child(screen)
	get_tree().create_timer(GIVE_UP_AFTER).timeout.connect(give_up)
	play()


func _process(_delta: float) -> void:
	var raider := own_raider()
	if raider != null and not watched_guns.has(raider.get_node("Gun")):
		watched_guns[raider.get_node("Gun")] = true
		raider.get_node("Gun").child_entered_tree.connect(func(child: Node) -> void:
			if child is Node2D:
				shots += 1)


func play() -> void:
	match part:
		"launched":
			await leave_a_launched_raid()
		"host":
			await play_host()
		"guest":
			await play_guest()
		"stayer":
			await play_stayer()
	get_tree().quit()


# Started with --host. Once the player has left, the menu must work as if the game had started with it.
func leave_a_launched_raid() -> void:
	await until(func() -> bool: return own_raider() != null)
	press_escape()
	await click("Leave")
	await click("EndRaid")
	await click("Host")
	await until(func() -> bool: return current().name != "MainMenu")
	report("hosted again", {"screen": current().name})


func play_host() -> void:
	await host_a_raid(1)
	# The guest leaves.
	await marked("guest_left")
	await until(func() -> bool: return raiders() == 2)
	# The Raid goes on behind the host's own menu.
	press_escape()
	var stayer: Node2D = current().get_node("Raiders").get_children().filter(
			func(raider: Node2D) -> bool: return raider != own_raider())[0]
	var before := stayer.position
	mark("host_menu")
	await marked("stayer_moved")
	report("behind the menu", {"moved": stayer.position.distance_to(before), "paused": get_tree().paused})
	await click("Leave")
	await seconds(PAUSE)
	var warning := warning_shows()
	var screen_while_warned := str(current().name)
	# Back out, and the menu starts over.
	press_escape()
	press_escape()
	await frames(2)
	report("warning", {"shows": warning, "screen": screen_while_warned,
			"shows_after_reopening": warning_shows() or button_shows("EndRaid")})
	await click("Leave")
	await click("EndRaid")
	await until(func() -> bool: return current().name == "MainMenu")
	report("left", {"message": message()})
	await marked("guest_refused")
	await host_a_raid(2)
	report("second raid")
	mark("second_raid")
	# One after the other, because Godot logs an error when two connections end in the same moment.
	await until(func() -> bool: return raiders() == 1)


func play_guest() -> void:
	await join_a_raid(1)
	await try_the_menu()
	press_escape()
	await click("Leave")
	await until(func() -> bool: return current().name == "MainMenu")
	report("left", {"message": message()})
	mark("guest_left")
	await join()
	await until(func() -> bool: return current().name == "MainMenu" and message() != "")
	report("refused", {"message": message()})
	mark("guest_refused")
	await join_a_raid(2)
	report("second raid")
	await marked("second_raid")


func play_stayer() -> void:
	await join_a_raid(1)
	await marked("host_menu")
	report("guest gone", {"raiders": raiders()})
	Input.action_press("move_down")
	await seconds(PAUSE)
	Input.action_release("move_down")
	await seconds(PAUSE)
	mark("stayer_moved")
	await until(func() -> bool: return current().name == "MainMenu")
	report("host left", {"message": message()})
	await join_a_raid(2)
	report("second raid")
	await until(func() -> bool: return raiders() == 2)


# While the menu is open, the Raider stays where it is and does not shoot. Resume gives the controls back.
func try_the_menu() -> void:
	await seconds(PAUSE)
	press_escape()
	await seconds(PAUSE)
	var before := own_position()
	Input.action_press("move_down")
	Input.action_press("fire")
	await seconds(PAUSE)
	var moved := own_position().distance_to(before)
	var shots_while_open := shots
	var menu_was_open := button_shows("Resume")
	var crosshair_showed := crosshair_shows()
	Input.action_release("move_down")
	# The mouse button goes down on Resume, and the game reads it as the trigger until it comes up.
	await click("Resume")
	await seconds(PAUSE)
	report("menu", {"open": menu_was_open, "crosshair_while_open": crosshair_showed, "moved": moved,
			"shots": shots_while_open, "shots_after_resume": shots, "open_after_resume": button_shows("Resume"),
			"crosshair_after_resume": crosshair_shows()})
	before = own_position()
	Input.action_press("move_down")
	Input.action_press("fire")
	await seconds(PAUSE)
	Input.action_release("move_down")
	Input.action_release("fire")
	report("resumed", {"moved": own_position().distance_to(before), "shots": shots})


func host_a_raid(number: int) -> void:
	await click("Host")
	await click("RouterQuestion/Buttons/No")
	mark("hosting_%d" % number)
	for count in range(1, 4):
		await until(func() -> bool: return names().size() >= count)
		report("lobby %d of %d" % [number, count])
	await click("Start")
	await until(func() -> bool: return raiders() == 3)


func join_a_raid(number: int) -> void:
	await marked("hosting_%d" % number)
	await join()
	await until(func() -> bool: return raiders() == 3)


func join() -> void:
	await until(func() -> bool: return current().name == "MainMenu")
	var address: LineEdit = current().get_node("Middle/Rows/Joining/Address")
	address.text = "127.0.0.1"
	address.text_changed.emit(address.text)
	await click("Joining/Join")


func press_escape() -> void:
	for pressed in [true, false]:
		var key := InputEventKey.new()
		key.keycode = KEY_ESCAPE
		key.physical_keycode = KEY_ESCAPE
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


func warning_shows() -> bool:
	var warning: Label = current().find_child("Rows", true, false).get_node("Warning")
	return warning.is_visible_in_tree()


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


func own_position() -> Vector2:
	return own_raider().position


func crosshair_shows() -> bool:
	return own_raider().get_node("Crosshair").visible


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
