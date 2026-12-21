extends Node
# Plays one part in lobby.py: runs the real game without launch options, uses its menu and its Lobby like a player,
# and reports what this player sees.

# Long enough for everyone to see what changed before the next thing happens, also with few frames per second.
const PAUSE := 1.0
const GIVE_UP_AFTER := 40.0
# In pixels, and a bit less than they are apart when they touch.
const RAIDER_SIZE := 27.0

var part := OS.get_environment("PROBE_PART")
var everyone := int(OS.get_environment("PROBE_EVERYONE"))
var main: Node
var running := 0.0
var last_report := {}
# How long this player has seen the same.
var unchanged_for := 0.0
var saw_everyone := false
var was_connected := false


func _ready() -> void:
	main = load("res://scenes/main.tscn").instantiate()
	add_child(main)


func _process(delta: float) -> void:
	running += delta
	unchanged_for += delta
	var seen := look()
	if seen != last_report:
		last_report = seen
		unchanged_for = 0.0
		print("PROBE ", JSON.stringify(seen))
	saw_everyone = saw_everyone or seen.names.size() == everyone
	if running > GIVE_UP_AFTER:
		get_tree().quit()
	elif unchanged_for > PAUSE:
		unchanged_for = 0.0
		act(seen)


func act(seen: Dictionary) -> void:
	match seen.screen:
		"MainMenu" when was_connected:
			press("Quit")
		"MainMenu":
			was_connected = true
			rows().get_node("Name").text = OS.get_environment("PROBE_NAME")
			if part == "lobby_host":
				press("Host")
			else:
				var address: LineEdit = rows().get_node("Joining/Address")
				address.text = OS.get_environment("PROBE_ADDRESS")
				address.text_changed.emit(address.text)
				press("Joining/Join")
		"Lobby" when part == "lobby_leaver" and saw_everyone:
			press("Leave")
		"Lobby" when part == "lobby_host" and saw_everyone and seen.names.size() == everyone - 1:
			press("Start")
		"Game" when part == "raid_leaver" and seen.raiders == everyone - 1:
			get_tree().quit()
		"Game" when part == "lobby_host" and seen.raiders == everyone - 2:
			get_tree().quit()


func press(button_path: String) -> void:
	var button: Button = rows().get_node(button_path)
	if button.is_visible_in_tree() and not button.disabled:
		button.pressed.emit()


func look() -> Dictionary:
	var screen := main.get_child(-1)
	var seen := {
		"screen": screen.name,
		"name": "", "address": "",
		"names": [], "may_start": false, "own_address": "",
		"raiders": 0, "party_size": 0, "overlap": false,
	}
	match str(screen.name):
		"MainMenu":
			seen.name = rows().get_node("Name").text
			seen.address = rows().get_node("Joining/Address").text
		"Lobby":
			seen.names = Array(rows().get_node("List/Names").text.split("\n", false))
			seen.may_start = rows().get_node("Start").is_visible_in_tree()
			var own_address: Label = rows().get_node("ForHost/Address")
			seen.own_address = own_address.text if own_address.is_visible_in_tree() else ""
		"Game":
			seen.raiders = screen.get_node("Raiders").get_child_count()
			seen.party_size = screen.PartySize
			seen.overlap = overlap(screen.get_node("Raiders").get_children())
	return seen


func overlap(raiders: Array[Node]) -> bool:
	return raiders.any(func(one: Node2D) -> bool: return raiders.any(func(other: Node2D) -> bool:
		return one != other and one.position.distance_to(other.position) < RAIDER_SIZE))


func rows() -> Node:
	return main.get_child(-1).get_node("Middle/Rows")
