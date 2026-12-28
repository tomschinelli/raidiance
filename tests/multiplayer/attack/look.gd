extends "res://tests/multiplayer/attack/step.gd"

# In pixels, from where the guest begins. The others stand further away than that, so nobody is in the way.
const WALKS_UP_TO := 60.0
# In pixels. More than a crescent that hangs in the air could seem to move.
const CLEARLY_MOVED := 15.0

# What this player saw of each Swing.
var seen := []
var sound_starts := 0
var was_playing := false


func _process(_delta: float) -> void:
	var is_playing: bool = sword_of("guest").get_node("Sound").playing
	if is_playing and not was_playing:
		sound_starts += 1
	was_playing = is_playing
	if probe.part == "guest":
		turn_around_if_far()


func play_host() -> void:
	await watch_two_swings()


func play_onlooker() -> void:
	await watch_two_swings()


# Walks all the time, so that a crescent which goes along is somewhere else for everyone, however late they see it.
func play_guest() -> void:
	walk("move_right")
	# At the same time as the Swings.
	watch_two_swings()
	for number in 2:
		await swing()
		await until("everyone to be done with the crescent", func() -> bool: return seen.size() > number)
	set_process(false)
	stand_still()


func turn_around_if_far() -> void:
	var walked: float = raider_of("me").ShownPosition.x - probe.PLACES["guest"].x
	if absf(walked) > WALKS_UP_TO:
		walk("move_left" if walked > 0 else "move_right")


func walk(direction: String) -> void:
	stand_still()
	Input.action_press(direction)


func stand_still() -> void:
	Input.action_release("move_left")
	Input.action_release("move_right")


func watch_two_swings() -> void:
	for number in 2:
		var swing_seen := await watch_swing()
		await until_everyone("see crescent %d go away" % (number + 1))
		seen.append(swing_seen)
	note("seen", seen)
	note("sound_starts", sound_starts)


func watch_swing() -> Dictionary:
	var sword := sword_of("guest")
	var crescent: Node2D = sword.get_node("Crescent")
	await until("the guest to Swing", is_swinging.bind("guest"))
	var from := "Right" if angle_difference(sword.global_rotation, crescent.global_rotation) > 0 else "Left"
	await until("the Swing of the guest to end", func() -> bool: return not is_swinging("guest"))
	var hangs := crescent.visible
	var spot := crescent.global_position
	var raider_was_at := sword.global_position
	await until("the crescent to go away and the Raider to walk on", func() -> bool:
		return not crescent.visible and sword.global_position.distance_to(raider_was_at) > CLEARLY_MOVED)
	return {
		"from": from,
		"hangs": hangs,
		"crescent_moved": crescent.global_position.distance_to(spot),
	}
