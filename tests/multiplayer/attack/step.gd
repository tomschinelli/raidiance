extends Node
# What every step of the session can use. A step extends it and says what each part does. It ends once all three are done.

# The probe that plays the step.
var probe: Node
# For each part, the name of each Enemy at which this player saw the blade stop.
var stops := {"host": [], "guest": [], "onlooker": []}
var showed_stops := {}


func play_host() -> void:
	pass


func play_guest() -> void:
	pass


func play_onlooker() -> void:
	pass


# --- What a player does ---

# As short as a click can be. The own Swing shows after it, if there is one.
func click() -> void:
	Input.action_press("attack")
	await frames(1)
	Input.action_release("attack")


# The Raider keeps facing that way after it.
func aim(direction: String) -> void:
	Input.action_press(direction)
	await frames(2)
	Input.action_release(direction)


func press_escape() -> void:
	for is_pressed in [true, false]:
		var key := InputEventKey.new()
		key.keycode = KEY_ESCAPE
		key.physical_keycode = KEY_ESCAPE
		key.pressed = is_pressed
		probe.screen.push_input(key)


# --- What they see. A part is "host", "guest", "onlooker" or "me" ---

func raider_of(part: String) -> Node2D:
	return probe.raider_of(part)


func sword_of(part: String) -> Node2D:
	return probe.sword_of(part)


func is_swinging(part: String) -> bool:
	return probe.side_shown(part) != ""


# The side of each Swing since the step began, the one under way included.
func swings_of(part: String) -> Array:
	return probe.swings[probe.part if part == "me" else part]


# To be called in each frame. Adds to stops, and returns the parts whose blade this player sees stop from now on.
func watch_stops() -> Array:
	var newly := []
	for part: String in stops:
		var enemy: String = sword_of(part).ShownContact
		if enemy != "" and enemy != showed_stops.get(part, ""):
			stops[part].append(enemy)
			newly.append(part)
		showed_stops[part] = enemy
	return newly


# For the .py file of the step, which gets it as report["notes"][what].
func note(what: String, value: Variant) -> void:
	probe.notes[what] = value


# --- Waiting ---

func until(condition: Callable) -> void:
	while not condition.call():
		await frames(1)


func seconds(time: float) -> void:
	await get_tree().create_timer(time).timeout
	# A timer ends after the game has had its frame, so a click right now would be lost.
	await frames(1)


func frames(count: int) -> void:
	for frame in count:
		await get_tree().process_frame
