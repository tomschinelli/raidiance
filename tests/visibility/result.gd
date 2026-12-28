extends "part.gd"
# Is the only Raider and is Downed, and reports what the screen says about it before and after.

# Where the only Raider stands, in the Light.
const STANDS_AT := Vector2(512, 470)


func play() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	var raider := raider_of("host")
	raider.position = STANDS_AT
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	report(await seen_by("standing", raider))
	await be_downed(raider)
	report(await seen_by("wiped out", raider))
	get_tree().quit()


func seen_by(pose: String, raider: Node2D) -> Dictionary:
	var notice: CanvasLayer = game.get_node("RaidResultNotice")
	var words: Label = notice.get_node("Words")
	var area := words.get_global_rect()
	var picture := await screenshot()
	var was_visible := notice.visible
	notice.hide()
	var without_words := await screenshot()
	notice.visible = was_visible
	return {
		"pose": pose,
		"shows": largest_difference(picture, without_words, Rect2i(area)),
		"text": words.text,
		"middle": area.get_center().x / picture.get_width(),
		"covers_downed": area.intersects(raider.get_node("PlayerController/DownedNotice/Word").get_global_rect()),
	}
