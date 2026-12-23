extends "part.gd"
# Is the only Raider and then has company, who is then Downed, and reports what the screen says about them each time.

# Where the host's Raider stands, in the Light.
const STANDS_AT := Vector2(512, 470)
# The one light colour of every name. The same as in PartyList.cs.
const NAME_COLOUR := Color("d8d8e0")


func play() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	raider_of("host").position = STANDS_AT
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	report(await seen_in("alone"))
	add_someone_out_of_sight()
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	report(await seen_in("standing"))
	raider_of("other").set("IsDowned", true)
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	report(await seen_in("downed"))
	get_tree().quit()


func seen_in(pose: String) -> Dictionary:
	var list: CanvasLayer = game.get_node("PartyList")
	var rows := list.get_node("Rows").get_children()
	if rows.is_empty():
		return {"pose": pose, "rows": []}
	var row: Label = rows[0]
	var area := Rect2i(row.get_global_rect())
	var picture := await screenshot()
	list.hide()
	var without_list := await screenshot()
	list.show()
	var closest := 1.0
	for x in range(area.position.x, area.end.x):
		for y in range(area.position.y, area.end.y):
			closest = minf(closest, difference(picture.get_pixel(x, y), NAME_COLOUR))
	return {
		"pose": pose,
		"rows": rows.map(func(label: Label) -> String: return label.text),
		"shows": largest_difference(picture, without_list, area),
		"off_colour": closest,
		"at": [area.get_center().x / float(picture.get_width()), area.get_center().y / float(picture.get_height())],
	}
