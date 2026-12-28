extends Node
# What every step of the session can use. A step extends it and says what each part does. It ends once all three are done.

const MenuPlayer := preload("res://tests/multiplayer/menu_player.gd")
# Once the blade is gone.
const UNTIL_CLICK_COUNTS := 0.25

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

# The way to Swing. The Swing is over for everyone after it, and the next click counts.
func swing() -> void:
	var before := swings_of("me").size()
	await click()
	# A click that is a little early starts its Swing later, so wait for that and not only for no Swing.
	await until("their own Swing to show", func() -> bool: return swings_of("me").size() > before)
	await until_all_saw_own_swing("end")
	await seconds(UNTIL_CLICK_COUNTS)


# Only for a step that tests the click itself: one that is held, refused, or cut off by a state. As short as a click can
# be. The own Swing shows after it, if there is one.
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
	MenuPlayer.press_key_on(probe.screen, KEY_ESCAPE)


# --- What they see. A part is "host", "guest", "onlooker" or "me" ---

func raider_of(part: String) -> Node2D:
	return probe.raider_of(part)


# For a step that sends a message itself, as a cheating or late computer would.
func gateway_of(part: String) -> Node:
	return raider_of(part).get_node("NetworkGateway")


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

# What it waits for completes the sentence "waiting for ...", in the report of a step that gives up.
func until(what: String, condition: Callable) -> void:
	while not condition.call():
		# In each frame, because a step can wait for two things at once.
		probe.doing = "waiting for " + what
		await frames(1)
	probe.doing = probe.BETWEEN_WAITS


# Goes on once all three have got here, each with what they see on their own screen. What one player does can reach
# another one late, or two things at once. All three call it with the same words, which complete "everyone to ...".
func until_everyone(what: String) -> void:
	probe.tell(what)
	await until_all_told(what)


# For the last Swing of this player. Else the next one, or a state that ends it, could reach the others in the same
# frame, and they would never draw it.
func until_all_saw_own_swing(begin_or_end: String) -> void:
	await until_all_told(probe.swing_seen(probe.part, begin_or_end))


func until_all_told(what: String) -> void:
	await until("everyone to " + what, func() -> bool:
		return probe.PARTS.all(func(part: String) -> bool: return probe.has_told(part, what)))


func seconds(time: float) -> void:
	await get_tree().create_timer(time).timeout
	# A timer ends after the game has had its frame, so a click right now would be lost.
	await frames(1)


func frames(count: int) -> void:
	for frame in count:
		await get_tree().process_frame
