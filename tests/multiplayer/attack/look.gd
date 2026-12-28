extends "res://tests/multiplayer/attack/step.gd"

# For the others, who see it a little later.
const PAUSE := 0.2

var sound_starts := 0
var was_playing := false


func _process(_delta: float) -> void:
	var is_playing: bool = sword_of("guest").get_node("Sound").playing
	if is_playing and not was_playing:
		sound_starts += 1
	was_playing = is_playing


func play_host() -> void:
	await watch_two_swings()


func play_onlooker() -> void:
	await watch_two_swings()


# Walks on all the time, so that a crescent which goes along would be somewhere else at the end.
func play_guest() -> void:
	var seen := []
	for direction in ["move_right", "move_left"]:
		Input.action_press(direction)
		await click()
		seen.append(await watch_swing())
		Input.action_release(direction)
		await seconds(PAUSE)
	report(seen)


func watch_two_swings() -> void:
	report([await watch_swing(), await watch_swing()])


func watch_swing() -> Dictionary:
	var sword := sword_of("guest")
	var crescent: Node2D = sword.get_node("Crescent")
	await until(is_swinging.bind("guest"))
	var from := "Right" if angle_difference(sword.global_rotation, crescent.global_rotation) > 0 else "Left"
	await until(func() -> bool: return not is_swinging("guest"))
	var hangs := crescent.visible
	var spot := crescent.global_position
	var raider_was_at := sword.global_position
	await until(func() -> bool: return not crescent.visible)
	return {
		"from": from,
		"hangs": hangs,
		"crescent_moved": crescent.global_position.distance_to(spot),
		"raider_moved": sword.global_position.distance_to(raider_was_at),
	}


func report(seen: Array) -> void:
	note("seen", seen)
	note("sound_starts", sound_starts)
