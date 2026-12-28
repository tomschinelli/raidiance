extends "res://tests/multiplayer/attack/step.gd"

# From the middle of a Raider to the middle of whatever is next to them. Within the reach of a Swing.
const NEXT_TO := 45.0
# Once the blade is gone.
const UNTIL_CLICK_COUNTS := 0.25

const DUMMY := "TestRoom/Dummies/InFront"
const STALKER := "TestRoom/Stalkers/SouthEast"

# For each part, the name of each Enemy at which this player saw the blade stop, and how far from the middle of that
# Enemy the blade was drawn.
var stops := {"host": [], "guest": [], "onlooker": []}
var pixels_beside := []
var showed := {}


func _process(_delta: float) -> void:
	for part: String in stops:
		var enemy: String = sword_of(part).ShownContact
		if enemy != "" and enemy != showed.get(part, ""):
			stops[part].append(enemy)
			pixels_beside.append(pixels_from_blade_to_enemy(part))
		showed[part] = enemy
	note("stops", stops)
	note("pixels_beside", pixels_beside)


# At a target dummy. The host also puts the guest at a Stalker, with the onlooker in the way of the blade.
func play_host() -> void:
	var stalker: Node2D = enemy_of("guest")
	var stalker_was_at := stalker.position
	var guest := raider_of("guest")
	stalker.position = guest.position + Vector2(NEXT_TO, 0)
	raider_of("onlooker").position = guest.position + Vector2.from_angle(1.0) * NEXT_TO
	raider_of("host").position = enemy_of("host").position - Vector2(NEXT_TO, 0)

	await swing_at_enemy_and_past_it()
	await until(func() -> bool: return swings_of("guest").size() == 3 and not is_swinging("guest"))
	stalker.position = stalker_was_at


func play_guest() -> void:
	await until(func() -> bool: return is_next_to("guest", "onlooker"))
	await swing_at_enemy_and_past_it()


func play_onlooker() -> void:
	await until(func() -> bool: return ["host", "guest"].all(func(other: String) -> bool:
		return swings_of(other).size() == 3 and not is_swinging(other)))
	note("health", raider_of("me").HealthFraction)


# The first one stops. The other two are aimed away and go through.
func swing_at_enemy_and_past_it() -> void:
	await until(func() -> bool:
		return raider_of("me").ShownPosition.distance_to(enemy_of(probe.part).ShownPosition) < NEXT_TO + 1)
	await aim("aim_right")
	await click()
	for number in 2:
		await until(func() -> bool: return not is_swinging("me"))
		await seconds(UNTIL_CLICK_COUNTS)
		await aim("aim_left")
		await click()


func aim(direction: String) -> void:
	Input.action_press(direction)
	await frames(2)
	Input.action_release(direction)


# --- What they see ---

func enemy_of(part: String) -> Node2D:
	return probe.game.get_node(DUMMY if part == "host" else STALKER)


func is_next_to(one: String, other: String) -> bool:
	return raider_of(one).ShownPosition.distance_to(raider_of(other).ShownPosition) < NEXT_TO + 1


# From the line that the blade is drawn along to the middle of the Enemy.
func pixels_from_blade_to_enemy(part: String) -> float:
	var blade: Line2D = sword_of(part).get_node("Blade")
	var hilt := blade.to_global(blade.get_point_position(0))
	var tip := blade.to_global(blade.get_point_position(1))
	var enemy: Vector2 = enemy_of(part).ShownPosition
	return Geometry2D.get_closest_point_to_segment(enemy, hilt, tip).distance_to(enemy)
