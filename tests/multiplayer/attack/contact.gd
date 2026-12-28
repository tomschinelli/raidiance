extends "res://tests/multiplayer/attack/step.gd"

# From the middle of a Raider to the middle of whatever is next to them. Within the reach of a Swing.
const NEXT_TO := 45.0

const DUMMY := "TestRoom/Dummies/InFront"
const STALKER := "TestRoom/Stalkers/SouthEast"

# How far from the middle of the Enemy the blade was drawn, each time this player saw one stop.
var pixels_beside := []


func _process(_delta: float) -> void:
	for part: String in watch_stops():
		pixels_beside.append(pixels_from_blade_to_enemy(part))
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
	await until_three_swings_of("guest")
	stalker.position = stalker_was_at


func play_guest() -> void:
	await until("the onlooker to be next to the guest", func() -> bool: return is_next_to("guest", "onlooker"))
	await swing_at_enemy_and_past_it()


func play_onlooker() -> void:
	await until_three_swings_of("host")
	await until_three_swings_of("guest")
	note("health", raider_of("me").HealthFraction)


func until_three_swings_of(part: String) -> void:
	await until("the third Swing of the %s to end" % part, func() -> bool:
		return swings_of(part).size() == 3 and not is_swinging(part))


# The first one stops. The other two are aimed away and go through.
func swing_at_enemy_and_past_it() -> void:
	await until("their own Raider to be next to the Enemy", func() -> bool:
		return raider_of("me").ShownPosition.distance_to(enemy_of(probe.part).ShownPosition) < NEXT_TO + 1)
	await aim("aim_right")
	await swing()
	await aim("aim_left")
	await swing()
	await swing()


# --- What they see ---

func enemy_of(part: String) -> Node2D:
	return probe.game.get_node(DUMMY if part == "host" else STALKER)


func is_next_to(one: String, other: String) -> bool:
	return raider_of(one).ShownPosition.distance_to(raider_of(other).ShownPosition) < NEXT_TO + 1


# From the line that the blade is drawn along to the middle of the Enemy.
func pixels_from_blade_to_enemy(part: String) -> float:
	var blade: Node2D = sword_of(part).get_node("Blade")
	var hilt := blade.global_position
	var tip := blade.to_global(Vector2(blade.Length, 0))
	var enemy: Vector2 = enemy_of(part).ShownPosition
	return Geometry2D.get_closest_point_to_segment(enemy, hilt, tip).distance_to(enemy)
