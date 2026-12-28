extends "floor.gd"
# Compares the rules with the picture all over the Room, from several viewpoints.


# Takes one picture per viewpoint without any Raider, then asks the rules about a second Raider all over it.
func play() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	var viewer := raider_of("host")
	var other: Node2D = game.get_node("RaiderSpawner").spawn([SECOND_PLAYER, viewer.position, 1])
	var view := game.get_node("LevelOverseerView")
	viewer.get_node("Figure").hide()
	other.get_node("Figure").hide()
	lay_even_floor()
	for pose in poses:
		viewer.position = to_vector(pose.at)
		aim = Vector2.from_angle(deg_to_rad(pose.aim))
		if pose.carries:
			var portable: Node2D = game.get_node("TestRoom/LightSources/Portable")
			# Its picture and the prompt would be in the way of the floor.
			portable.get_node("Sprite").hide()
			viewer.get_node("PlayerController/UsePrompt").hide()
			portable.BeUsedByOnHost(viewer)
		await get_tree().create_timer(SETTLE_SECONDS).timeout
		var picture := await screenshot()
		var unlimited := await screenshot_without_cover(viewer)
		var spots := []
		for spot in open_spots(pose.spacing):
			if not is_on_screen(picture, spot):
				continue
			other.position = spot
			spots.append({
				"at": [spot.x, spot.y],
				"exposed": view.Describe(other).begins_with("exposed"),
				"seen": view.Describe(viewer).contains(str(other.name)),
				"brightness": color_at(picture, spot).get_luminance(),
				"without_line_of_sight": color_at(unlimited, spot).get_luminance(),
			})
		report({"pose": pose.name, "spots": spots, "viewer_exposed": view.Describe(viewer).begins_with("exposed")})
	get_tree().quit()
