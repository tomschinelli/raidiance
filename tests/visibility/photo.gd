extends "part.gd"
# Saves a picture of one spot, for --shoot.

const HOLD_TRIGGER := 0.1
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
	await get_tree().create_timer(SETTLE_SECONDS).timeout
	if pose.press:
		# As an event, so that the game sees the action as just pressed on a whole frame.
		press(pose.press, true)
		await get_tree().create_timer(HOLD_TRIGGER).timeout
		press(pose.press, false)
		await get_tree().create_timer(SETTLE_SECONDS).timeout
	if pose.downed:
		await be_downed(raider_of("host"))
	var picture := await screenshot()
	if pose.close_up:
		picture = close_up_of(picture, middle)
	picture.save_png(pose.out)
	get_tree().quit()


func close_up_of(picture: Image, world: Vector2) -> Image:
	var most := picture.get_size() - CLOSE_UP
	var corner := (pixel_of(world) - CLOSE_UP / 2).clamp(Vector2i.ZERO, most)
	var part_of_it := picture.get_region(Rect2i(corner, CLOSE_UP))
	part_of_it.resize(CLOSE_UP.x * 4, CLOSE_UP.y * 4, Image.INTERPOLATE_NEAREST)
	return part_of_it


func press(action: String, pressed: bool) -> void:
	var event := InputEventAction.new()
	event.action = action
	event.pressed = pressed
	Input.parse_input_event(event)
