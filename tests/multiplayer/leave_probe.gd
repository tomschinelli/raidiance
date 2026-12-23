extends "res://tests/multiplayer/menu_player.gd"
# Plays one part in leave.py.

# Long enough for what the host decides to reach everyone, also with few frames per second.
const PAUSE := 1.0
const PARTY_SIZE := 3

var shots := 0
var watched_guns := {}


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
	await host_a_raid(1, PARTY_SIZE)
	keep_stalkers_still()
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
	await host_a_raid(2, PARTY_SIZE)
	report("second raid")
	mark("second_raid")
	# Stays until the others have seen the Raid too.
	await until(func() -> bool: return raiders() == 1)


func play_guest() -> void:
	await join_a_raid(1, PARTY_SIZE)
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
	await join_a_raid(2, PARTY_SIZE)
	report("second raid")
	await marked("second_raid")


func play_stayer() -> void:
	await join_a_raid(1, PARTY_SIZE)
	await marked("host_menu")
	report("guest gone", {"raiders": raiders()})
	Input.action_press("move_down")
	await seconds(PAUSE)
	Input.action_release("move_down")
	await seconds(PAUSE)
	mark("stayer_moved")
	await until(func() -> bool: return current().name == "MainMenu")
	report("host left", {"message": message()})
	await join_a_raid(2, PARTY_SIZE)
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


func warning_shows() -> bool:
	var warning: Label = current().find_child("Rows", true, false).get_node("Warning")
	return warning.is_visible_in_tree()


func own_position() -> Vector2:
	return own_raider().position


func crosshair_shows() -> bool:
	return own_raider().get_node("Crosshair").visible
