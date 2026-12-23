extends "part.gd"
# Is Downed, and compares the picture before and after, and while looking the other way. Then a second Raider without a
# player revives them, and the other way round.

# Where "downed" stands, in the Light, and the floor to either side of them, clear of them and of the word.
const LYING_AT := Vector2(512, 470)
const FLOOR_SIZE := Vector2(100, 60)
const FLOOR_LEFT := Vector2(-160, -30)
const FLOOR_RIGHT := Vector2(60, -30)

# Where the other stands, clear of the rings.
const OTHER_BESIDE := Vector2(-46, 0)
const HALF_A_REVIVE := 1.5
# The same as in DownedNotice.cs and UsePrompt.cs.
const RADIUS_IN_MIDDLE := 44.0
const RADIUS_AT_PROMPT := 11.0


func play() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	var raider := raider_of("host")
	raider.position = LYING_AT
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	report(await seen_by("standing", raider))
	await be_downed(raider)
	report(await seen_by("downed", raider))
	aim = Vector2.LEFT
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	report(await seen_by("downed, looking left", raider))
	aim = Vector2.RIGHT

	game.get_node("RaiderSpawner").SpawnRaider(2)
	var other: Node2D = raider_of("other")
	other.position = LYING_AT + OTHER_BESIDE
	raider.Use(other)
	await get_tree().create_timer(HALF_A_REVIVE).timeout
	report(await ring_on(raider.get_node("DownedNotice"), "being revived", RADIUS_IN_MIDDLE))
	await get_tree().create_timer(HALF_A_REVIVE + SETTLE_SECONDS).timeout
	report(await seen_by("revived", raider))

	other.set("IsDowned", true)
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	press("use", true)
	await get_tree().create_timer(HALF_A_REVIVE).timeout
	report(await ring_on(raider.get_node("UsePrompt"), "reviving", RADIUS_AT_PROMPT))
	get_tree().quit()


# How clearly the ring shows on its right and its left side. It fills clockwise from the top.
func ring_on(hud: CanvasLayer, pose: String, radius: float) -> Dictionary:
	var ring: Node2D = hud.find_child("Ring", true, false)
	var middle := ring.global_position
	var picture := await screenshot()
	# Hiding it would not last, because the game shows it again in every frame.
	ring.modulate = Color.TRANSPARENT
	var without_ring := await screenshot()
	ring.modulate = Color.WHITE
	var shows := func(direction: Vector2) -> float:
		var spot := Vector2i(middle + direction * radius)
		return largest_difference(picture, without_ring, Rect2i(spot - Vector2i.ONE, Vector2i(3, 3)))
	return {
		"pose": pose,
		"at": [middle.x / picture.get_width(), middle.y / picture.get_height()],
		"right": shows.call(Vector2.RIGHT),
		"left": shows.call(Vector2.LEFT),
	}


func seen_by(pose: String, raider: Node2D) -> Dictionary:
	var notice: CanvasLayer = raider.get_node("DownedNotice")
	var picture := await screenshot()
	var was_visible := notice.visible
	notice.hide()
	var without_word := await screenshot()
	notice.visible = was_visible
	return {
		"pose": pose,
		"left": floor_look(picture, FLOOR_LEFT),
		"right": floor_look(picture, FLOOR_RIGHT),
		"word": largest_difference(picture, without_word, Rect2i(notice.get_node("Word").get_global_rect())),
	}


# How bright the floor there is, and how far its colours are from grey, on average.
func floor_look(picture: Image, offset: Vector2) -> Dictionary:
	var brightness := 0.0
	var colour := 0.0
	var count := 0
	for x in range(0, int(FLOOR_SIZE.x), 4):
		for y in range(0, int(FLOOR_SIZE.y), 4):
			var here := color_at(picture, LYING_AT + offset + Vector2(x, y))
			brightness += here.get_luminance()
			colour += maxf(here.r, maxf(here.g, here.b)) - minf(here.r, minf(here.g, here.b))
			count += 1
	return {"brightness": brightness / count, "colour": colour / count}


func largest_difference(a: Image, b: Image, area: Rect2i) -> float:
	var largest := 0.0
	for x in range(area.position.x, area.end.x):
		for y in range(area.position.y, area.end.y):
			largest = maxf(largest, difference(a.get_pixel(x, y), b.get_pixel(x, y)))
	return largest
