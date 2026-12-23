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
# How many times this player has had the main menu in front of them.
var menu_visits := 0
# Seconds from pressing Join until the menu shows why it failed, or -1 while it does not.
var waited_for_message := -1.0
var joined_at := 0.0
var real_version := ""
# What the host answered, for the straggler, who takes it only once the host has pressed Start.
var held_answer := []
var take_answer: Callable


func _ready() -> void:
	main = load("res://scenes/main.tscn").instantiate()
	main.child_entered_tree.connect(remove_stalkers)
	add_child(main)
	real_version = main.get_node("PartyConnection").Version
	if part == "straggler":
		take_answer = multiplayer.auth_callback
		multiplayer.auth_callback = hold_answer


# Else they could wipe out the Party, which ends the Raid.
func remove_stalkers(screen: Node) -> void:
	if screen.name == "Game":
		for stalker in screen.get_node("TestRoom/Stalkers").get_children():
			stalker.free()


func _process(delta: float) -> void:
	if not held_answer.is_empty() and FileAccess.file_exists(OS.get_environment("PROBE_STARTED_FILE")):
		take_answer.callv(held_answer)
		held_answer = []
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


func hold_answer(from: int, answer: PackedByteArray) -> void:
	held_answer = [from, answer]
	touch("PROBE_ANSWERED_FILE")


func touch(file_variable: String) -> void:
	FileAccess.open(OS.get_environment(file_variable), FileAccess.WRITE).close()


func act(seen: Dictionary) -> void:
	match seen.screen:
		"MainMenu":
			menu_visits += 1
			use_menu()
		# The check never lets a game ask the real router: the host answers no.
		"Lobby" when seen.router_question:
			press("RouterQuestion/Buttons/No")
		"Lobby" when part == "lobby_leaver" and saw_everyone:
			press("Leave")
		"Lobby" when part == "lobby_host" and saw_everyone and seen.names.size() == everyone - 1 and FileAccess.file_exists(OS.get_environment("PROBE_ANSWERED_FILE")):
			press("Start")
			touch("PROBE_STARTED_FILE")
		"Game" when part == "raid_leaver" and seen.raiders == everyone - 1:
			get_tree().quit()
		# The latecomer is refused while this Raid runs.
		"Game" when part == "lobby_host" and seen.raiders == everyone - 2 and FileAccess.file_exists(OS.get_environment("PROBE_DONE_FILE")):
			get_tree().quit()


# What each part does with the menu, visit by visit. Whoever has nothing more to do quits.
func use_menu() -> void:
	rows().get_node("Name").text = OS.get_environment("PROBE_NAME")
	var connection := main.get_node("PartyConnection")
	match [part, menu_visits]:
		["lobby_host", 1]:
			press("Host")
		# Refused for the version, then the right version joins.
		["lobby_guest", 1]:
			connection.Version = "another version"
			join()
		["lobby_guest", 2]:
			connection.Version = real_version
			join()
		# Refused because the Raid runs, cannot host because the host has the port, and is refused again.
		["latecomer", 1], ["latecomer", 3]:
			join()
		["latecomer", 2]:
			press("Host")
		["latecomer", _]:
			touch("PROBE_DONE_FILE")
			get_tree().quit()
		["unreachable", 1]:
			join(OS.get_environment("PROBE_WRONG_ADDRESS"))
		["unreachable", 2], [_, 1]:
			join()
		_:
			press("Quit")


func join(host_address := OS.get_environment("PROBE_ADDRESS")) -> void:
	var address: LineEdit = rows().get_node("Joining/Address")
	address.text = host_address
	address.text_changed.emit(address.text)
	joined_at = running
	waited_for_message = -1.0
	press("Joining/Join")


func press(button_path: String) -> void:
	var button: Button = rows().get_node(button_path)
	if button.is_visible_in_tree() and not button.disabled:
		button.pressed.emit()


func look() -> Dictionary:
	var screen := main.get_child(-1)
	var seen := {
		"screen": screen.name,
		"name": "", "address": "", "version": "", "message": "", "waited": -1.0,
		"names": [], "may_start": false, "router_question": false, "own_address": "",
		"raiders": 0, "party_size": 0, "overlap": false,
	}
	match str(screen.name):
		"MainMenu":
			seen.name = rows().get_node("Name").text
			seen.address = rows().get_node("Joining/Address").text
			var version: Label = screen.get_node("Version")
			seen.version = version.text if version.is_visible_in_tree() else ""
			var message: Label = rows().get_node("Message")
			seen.message = message.text if message.is_visible_in_tree() else ""
			if seen.message != "" and waited_for_message < 0.0:
				waited_for_message = snappedf(running - joined_at, 0.1)
			seen.waited = waited_for_message
		"Lobby":
			seen.names = Array(rows().get_node("List/Names").text.split("\n", false))
			seen.may_start = rows().get_node("Start").is_visible_in_tree()
			seen.router_question = rows().get_node("RouterQuestion").is_visible_in_tree()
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
