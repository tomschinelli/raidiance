extends "res://tests/multiplayer/attack/step.gd"

# Below the wall "Corner", with the host on its other side.
const HOST_AT := Vector2(240, 144)
const DUMMY_BEHIND_WALL := Vector2(240, 208)
# Above the wall "Block". One Stalker is behind it, and one beside the guest, on the way of the blade after the first.
const GUEST_AT := Vector2(1104, 464)
const STALKER_BEHIND_WALL := Vector2(1104, 528)
const STALKER_IN_FRONT := GUEST_AT + Vector2(37, 14)

const DUMMY := "TestRoom/PracticeDummies/Stalker"
const BEHIND := "TestRoom/Stalkers/SouthEast"
const IN_FRONT := "TestRoom/Stalkers/NorthWest"


func _process(_delta: float) -> void:
	watch_stops()
	note("stops", stops)


func play_host() -> void:
	var moved := {DUMMY: DUMMY_BEHIND_WALL, BEHIND: STALKER_BEHIND_WALL, IN_FRONT: STALKER_IN_FRONT}
	var were_at := {}
	for path: String in moved:
		were_at[path] = probe.game.get_node(path).position
		probe.game.get_node(path).position = moved[path]
	raider_of("host").position = HOST_AT
	raider_of("guest").position = GUEST_AT

	await arrive_at(HOST_AT)
	await aim("aim_down")
	await swing()
	await until_both_are_done()
	for path: String in were_at:
		probe.game.get_node(path).position = were_at[path]


# The next Swing has to come from the right, to pass the Stalker behind the wall first. So the guest Swings at nothing
# until one came from the left.
func play_guest() -> void:
	await arrive_at(GUEST_AT)
	await until("both Stalkers to be in their places", func() -> bool:
		return is_at(BEHIND, STALKER_BEHIND_WALL) and is_at(IN_FRONT, STALKER_IN_FRONT))
	await aim("aim_up")
	while swings_of("me").is_empty() or swings_of("me").back() != "Left":
		await swing()
	await aim("aim_down")
	await swing()


func play_onlooker() -> void:
	await until_both_are_done()


func arrive_at(spot: Vector2) -> void:
	await until("their own Raider to be at the wall", func() -> bool:
		return raider_of("me").ShownPosition.distance_to(spot) < 1)


func until_both_are_done() -> void:
	for part in ["host", "guest"]:
		await until("the last Swing of the %s to end" % part, is_done.bind(part))


func is_at(enemy: String, spot: Vector2) -> bool:
	return probe.game.get_node(enemy).ShownPosition.distance_to(spot) < 1


# Whether this player has seen the last Swing of that part: the one of the guest that is aimed at the Stalkers ends from
# the right.
func is_done(part: String) -> bool:
	var seen := swings_of(part)
	return not is_swinging(part) and not seen.is_empty() and (part == "host" or seen.back() == "Right" and seen.has("Left"))
