extends "part.gd"
# Looks at walls in the real window, which is stretched and zoomed.


func show_game(main: Node) -> void:
	screen = get_window()
	add_child(main)


# The real window listens to the real mouse, which is left alone.
func _process(_delta: float) -> void:
	pass


func play() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	var raider := raider_of("host")
	see_in_all_directions(raider)
	for pose in poses:
		raider.position = to_vector(pose.at)
		await get_tree().create_timer(SETTLE_SECONDS).timeout
		var scale_of_stretch := screen.get_stretch_transform().get_scale().x
		report({
			"pose": pose.name,
			"window": [screen.size.x, screen.size.y],
			"stretch": scale_of_stretch,
			"zoom": scale_of_stretch * screen.canvas_transform.get_scale().x,
			"brightness": brightness_at(pose.points, await screenshot()),
			"without_line_of_sight": brightness_at(pose.points, await screenshot_without_cover(raider)),
		})
	get_tree().quit()


# Leaves only walls to limit what the Raider sees, so that it does not matter where the real mouse is.
func see_in_all_directions(raider: Node2D) -> void:
	var surface: CanvasItem = raider.get_node("OwnPlayer/LineOfSight/Eye/Surface")
	surface.material.set_shader_parameter("half_angle", TAU)
