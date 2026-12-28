extends "part.gd"
# Is struck, and compares the picture with and without the health display.

# Where "sufferer" stands, in the Light, where a mix of red would darken, and how far from it the Strikes come, towards the right.
const SUFFERING_AT := Vector2(512, 420)
const STRIKE_FROM := Vector2(300, 0)
# In pixels of the window: how thick the edge is where its redness is measured, and that of the bar.
const EDGE_STRIP := 10
const BAR_AREA := Rect2i(10, 618, 110, 20)


# With and without the health display, at full health, just after a Strike, and in the last third once the
# flash is over, and what it adds each time, which must never be less than nothing. The game stands still
# for each pair of pictures, because even a still room has Light that stirs a little.
func play() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	process_mode = Node.PROCESS_MODE_ALWAYS
	game.process_mode = Node.PROCESS_MODE_PAUSABLE
	var raider := raider_of("host")
	raider.position = SUFFERING_AT
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	var hud: CanvasLayer = raider.get_node("PlayerController/HealthHud")
	report(await added_by("full", hud))
	raider.TakeStrikeOnHost(SUFFERING_AT + STRIKE_FROM)
	await get_tree().process_frame
	report(await added_by("flash", hud))
	raider.TakeStrikeOnHost(SUFFERING_AT + STRIKE_FROM)
	await get_tree().create_timer(SETTLE_SECONDS + 1.0).timeout
	report(await added_by("faint", hud))
	get_tree().quit()


# How much redder each edge is, and how much the bar and the middle of the screen change, with the largest
# amount that any pixel got darker.
func added_by(pose: String, hud: CanvasLayer) -> Dictionary:
	get_tree().paused = true
	hud.hide()
	var plain := await screenshot()
	hud.show()
	var picture := await screenshot()
	get_tree().paused = false
	picture.convert(Image.FORMAT_RGB8)
	plain.convert(Image.FORMAT_RGB8)
	var size := picture.get_size()
	var darkest := 0
	var edges := {"left": 0.0, "right": 0.0, "up": 0.0, "down": 0.0}
	var strips := {
		"left": Rect2i(0, 0, EDGE_STRIP, size.y), "right": Rect2i(size.x - EDGE_STRIP, 0, EDGE_STRIP, size.y),
		"up": Rect2i(0, 0, size.x, EDGE_STRIP), "down": Rect2i(0, size.y - EDGE_STRIP, size.x, EDGE_STRIP),
	}
	for edge in strips:
		edges[edge] = mean_red_added(picture, plain, strips[edge])
	var middle := Rect2i(size / 4, size / 2)
	for x in size.x:
		for y in size.y:
			var now := picture.get_pixel(x, y)
			var before := plain.get_pixel(x, y)
			darkest = maxi(darkest, roundi(255 * maxf(before.r - now.r, maxf(before.g - now.g, before.b - now.b))))
	return {
		"pose": pose,
		"darkest": darkest / 255.0,
		"edges": edges,
		"bar": mean_red_added(picture, plain, BAR_AREA),
		"middle": mean_red_added(picture, plain, middle),
	}


func mean_red_added(picture: Image, plain: Image, area: Rect2i) -> float:
	var total := 0.0
	for x in range(area.position.x, area.end.x):
		for y in range(area.position.y, area.end.y):
			total += picture.get_pixel(x, y).r - plain.get_pixel(x, y).r
	return total / (area.size.x * area.size.y)
