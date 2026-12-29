extends "part.gd"
# Saves a picture of one spot, or a series of them after a key press, for --shoot.

const HOLD_PRESS := 0.1
# In pixels of the window, which a close-up enlarges to four times their size.
const CLOSE_UP := Vector2i(320, 180)


func stalkers_to_keep() -> int:
	return 1 if poses[0].stalker else game.get_node("TestRoom/Stalkers").get_child_count()


# Stands at one spot, looks at a Stalker and presses an action if asked to, and saves what the screen shows there.
func play() -> void:
	while raiders().is_empty():
		await get_tree().process_frame
	var pose: Dictionary = poses[0]
	var middle := to_vector(pose.at)
	raider_of("host").position = middle
	if pose.stalker:
		var stalker: Node2D = game.get_node("TestRoom/Stalkers").get_child(0)
		# It decides nothing, so it stays and keeps facing the same way, but its figure still follows it.
		stalker.set_physics_process(false)
		aim = middle.direction_to(to_vector(pose.stalker))
		middle = to_vector(pose.stalker)
		stalker.position = middle
		stalker.Aim = deg_to_rad(pose.stalker[2])
		stalker.Hurt(stalker.HealthLeft * (1 - pose.health))
	if pose.light:
		game.get_node("TestRoom/LightSources/Portable").position = to_vector(pose.light)
	if pose.debug_view:
		show_debug_view()
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	var pictures: Array[Image] = []
	if pose.times:
		pictures = await series(pose, middle)
	else:
		if pose.press:
			press(pose.press, true)
			await get_tree().create_timer(HOLD_PRESS).timeout
			press(pose.press, false)
			await get_tree().create_timer(SETTLE_SECONDS).timeout
		if pose.downed:
			add_someone_out_of_sight()
			await be_downed(raider_of("host"))
		pictures = [framed(await screenshot(), pose, middle)]
	for index in pictures.size():
		pictures[index].save_png(pose.pictures[index])
	get_tree().quit()


# Presses the action, and takes for each time the first picture drawn at or after it. They are saved only
# afterwards, because writing one takes longer than a frame.
func series(pose: Dictionary, middle: Vector2) -> Array[Image]:
	press(pose.press, true)
	# The game sees the press at the start of the next frame.
	await get_tree().process_frame
	var pressed_at := Time.get_ticks_usec()
	var held := true
	var pictures: Array[Image] = []
	while pictures.size() < pose.times.size():
		await RenderingServer.frame_post_draw
		var seconds := (Time.get_ticks_usec() - pressed_at) / 1000000.0
		if seconds >= pose.times[pictures.size()]:
			var picture := framed(screen.get_texture().get_image(), pose, middle)
			while pictures.size() < pose.times.size() and seconds >= pose.times[pictures.size()]:
				pictures.append(picture)
		if held and seconds >= HOLD_PRESS:
			press(pose.press, false)
			held = false
	if held:
		press(pose.press, false)
	return pictures


# With the key that a developer pushes. It goes to the game's own screen, which the real keyboard does not reach.
func show_debug_view() -> void:
	var event := InputEventKey.new()
	event.keycode = KEY_F3
	event.pressed = true
	screen.push_input(event)


func framed(picture: Image, pose: Dictionary, middle: Vector2) -> Image:
	return close_up_of(picture, middle) if pose.close_up else picture


func close_up_of(picture: Image, world: Vector2) -> Image:
	var most := picture.get_size() - CLOSE_UP
	var corner := (pixel_of(world) - CLOSE_UP / 2).clamp(Vector2i.ZERO, most)
	var part_of_it := picture.get_region(Rect2i(corner, CLOSE_UP))
	part_of_it.resize(CLOSE_UP.x * 4, CLOSE_UP.y * 4, Image.INTERPOLATE_NEAREST)
	return part_of_it
