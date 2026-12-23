extends "part.gd"
# Is Downed, and compares the picture before and after, and while looking the other way.

# Where "downed" stands, in the Light, and the floor to either side of them, clear of them and of the word.
const LYING_AT := Vector2(512, 470)
const FLOOR_SIZE := Vector2(100, 60)
const FLOOR_LEFT := Vector2(-160, -30)
const FLOOR_RIGHT := Vector2(60, -30)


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
	get_tree().quit()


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
