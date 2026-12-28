extends Node
# What every step of the session can use. A step extends it and says what each part does. It ends once all three are done.

# The probe that plays the step.
var probe: Node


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
