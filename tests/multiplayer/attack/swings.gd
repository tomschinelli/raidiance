extends "res://tests/multiplayer/attack/step.gd"

# Longer than from one Swing to the next.
const HOLDS_FOR := 0.7
# Longer than an early click waits.
const NOTHING_MAY_START_FOR := 0.3


func play_host() -> void:
	await swing_twice(press_r2)


func play_guest() -> void:
	await swing_twice(press_left_mouse_button)


# Holding makes no second Swing, and a new click does.
func swing_twice(press: Callable) -> void:
	press.call(true)
	await frames(1)
	note("at_once", is_swinging("me"))
	await seconds(HOLDS_FOR)
	press.call(false)
	await frames(1)
	await until_all_saw_own_swing("end")
	press.call(true)
	await frames(1)
	press.call(false)


# The click goes down behind the menu and comes up after it, like one on Resume.
func play_onlooker() -> void:
	press_escape()
	await frames(1)
	press_left_mouse_button(true)
	await seconds(NOTHING_MAY_START_FOR)
	press_escape()
	await frames(1)
	press_left_mouse_button(false)
	await seconds(NOTHING_MAY_START_FOR)

	for other in ["host", "guest"]:
		await until("the second Swing of the %s to end" % other, func() -> bool:
			return swings_of(other).size() == 2 and not is_swinging(other))
	# Nobody attacks for someone else.
	for other in ["host", "guest"]:
		gateway_of(other).rpc_id(1, "PassOnAttackOnHost", 0)
	await click()
	note("at_once", is_swinging("me"))


func press_left_mouse_button(is_pressed: bool) -> void:
	var button := InputEventMouseButton.new()
	button.button_index = MOUSE_BUTTON_LEFT
	button.pressed = is_pressed
	send(button)


func press_r2(is_pressed: bool) -> void:
	var trigger := InputEventJoypadMotion.new()
	trigger.axis = JOY_AXIS_TRIGGER_RIGHT
	trigger.axis_value = 1.0 if is_pressed else 0.0
	send(trigger)


func send(event: InputEvent) -> void:
	Input.parse_input_event(event)
	# Else Godot keeps it for the next frame.
	Input.flush_buffered_events()
