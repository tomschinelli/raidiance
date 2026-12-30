extends "res://tests/multiplayer/menu_player.gd"
# PROTOTYPE. One of the two real windows of lamps_photos.py. They meet in the Lobby. Then both take each pose together and
# save a picture of it, or they walk around and measure how smoothly the game runs.

const TAKE_POSE_SECONDS := 0.6

var other := "guest" if part == "host" else "host"
var folder := OS.get_environment("LAMPS_FOLDER")
var frame_seconds := []
# Between one new place of the friend's Raider and the next, which comes from the other computer.
var friend_seconds := []
var friend_at := Vector2.INF
var last_news := 0
var is_measuring := false
var last_frame := 0


func before_start() -> void:
	screen.render_target_update_mode = SubViewport.UPDATE_ALWAYS


func _process(_delta: float) -> void:
	var now := Time.get_ticks_usec()
	if is_measuring:
		frame_seconds.append((now - last_frame) / 1_000_000.0)
		var place: Vector2 = friend().position
		if place != friend_at:
			friend_seconds.append((now - last_news) / 1_000_000.0)
			friend_at = place
			last_news = now
	last_frame = now


func play() -> void:
	await until(func() -> bool: return current().name == "MainMenu")
	current().get_node("Middle/Rows/Name").text = "Anna" if part == "host" else "Ben"
	if part == "host":
		await host_a_raid(1, 2)
	else:
		await join_a_raid(1, 2)
	await seconds(0.5)
	if OS.has_environment("LAMPS_SMOOTHNESS"):
		await measure_smoothness(float(OS.get_environment("LAMPS_SMOOTHNESS")))
		return
	if part == "host":
		keep_stalkers_still()
	for pose in JSON.parse_string(OS.get_environment("LAMPS_POSES")):
		await take(pose)


func take(pose: Dictionary) -> void:
	await meet("before " + pose.name)
	if part == "host":
		arrange(pose)
	await seconds(TAKE_POSE_SECONDS)
	var own: Dictionary = pose.get(part, {})
	for action in ["attack", "focus"]:
		if action in own.get("hold", []):
			Input.action_press(action)
		else:
			Input.action_release(action)
	if own.get("lantern", true) != own_lantern_is_on():
		await tap("lantern")
	if own.has("mode"):
		await tap("mode_%d" % own.mode)
	# In pixels of the Level, seen from the Raider.
	var aim: Array = own.get("aim", [100, 0])
	move_mouse_to(screen.get_canvas_transform() * (own_raider().global_position + Vector2(aim[0], aim[1])))
	if game().get_node("OptionsPanel").visible != pose.get("panel", true):
		press_key(KEY_TAB)
	await seconds(TAKE_POSE_SECONDS)
	await RenderingServer.frame_post_draw
	screen.get_texture().get_image().save_png(folder.path_join("%s_%s.png" % [pose.name, part]))
	await meet("after " + pose.name)


# All that only the Host can do.
func arrange(pose: Dictionary) -> void:
	var values: PackedFloat32Array = game().get_node("Options").Values
	for index: String in pose.get("options", {}):
		values[int(index)] = pose.options[index]
	game().get_node("Options").Values = values
	if pose.has("options"):
		game().get_node("EnemyRounds").StartAgainOnHost()
	for enemy in game().get_node("TestRoom/Stalkers").get_children():
		enemy.set_physics_process(false)
		for start: String in pose.get("wards", {}):
			if enemy.name.begins_with(start + "_") and not enemy.is_queued_for_deletion():
				enemy.WardNumbers = PackedFloat32Array(pose.wards[start])
	for lamp in game().get_node("TestRoom/Banelamps").get_children():
		lamp.HolderId = 0
	for raider in game().get_node("Raiders").get_children():
		var its: Dictionary = pose.get("host" if raider.name == "1" else "guest", {})
		if its.has("at"):
			raider.position = Vector2(its.at[0], its.at[1])
		if its.has("lamp"):
			game().get_node("TestRoom/Banelamps/%s" % its.lamp).HolderId = raider.name.to_int()
	var stalkers := game().get_node("TestRoom/Stalkers").get_children()
	for index in pose.get("stalkers", []).size():
		stalkers[index].position = Vector2(pose.stalkers[index][0], pose.stalkers[index][1])


# Both walk in circles and turn all the time, with the Stalkers around them.
func measure_smoothness(for_seconds: float) -> void:
	if part == "host":
		# Apart, and one of them near a Stalker, so that it has something to do.
		for raider in game().get_node("Raiders").get_children():
			raider.position = Vector2(700, 560) if raider.name == "1" else Vector2(560, 200)
	await meet("before measuring")
	last_news = Time.get_ticks_usec()
	is_measuring = true
	var ways := ["move_right", "move_down", "move_left", "move_up"]
	var steps := int(for_seconds / 0.5)
	for step in steps:
		for way in ways:
			Input.action_release(way)
		Input.action_press(ways[step % 4])
		var turn := step * 0.9
		for tick in 15:
			move_mouse_to(Vector2(screen.size) / 2 + Vector2.from_angle(turn + tick * 0.06) * 200)
			await get_tree().physics_frame
			await get_tree().physics_frame
	is_measuring = false
	var sorted := frame_seconds.duplicate()
	sorted.sort()
	report("smoothness", {"frames": sorted.size(), "mean_ms": 1000 * for_all(sorted) / sorted.size(),
			"p99_ms": 1000 * sorted[int(sorted.size() * 0.99)], "worst_ms": sorted.slice(-5).map(func(s: float) -> float: return snappedf(s * 1000, 0.1)),
			"longer_than_17_ms": sorted.filter(func(s: float) -> bool: return s > 0.017).size(),
			"news_of_friend_per_second": roundf(friend_seconds.size() / for_all(sorted)),
			"longest_without_ms": snappedf(friend_seconds.max() * 1000, 0.1),
			"downed": game().get_node("Raiders").get_children().any(func(raider: Node) -> bool: return raider.IsDowned)})
	await meet("measured")


func for_all(all: Array) -> float:
	return all.reduce(func(sum: float, one: float) -> float: return sum + one, 0.0)


func game() -> Node:
	return current()


func friend() -> Node2D:
	return game().get_node("Raiders").get_children().filter(func(raider: Node) -> bool: return raider != own_raider())[0]


func own_lantern_is_on() -> bool:
	return own_raider().Shining != 0


func meet(what: String) -> void:
	mark("%s %s" % [part, what])
	await marked("%s %s" % [other, what])


# At the start of a frame. Later in it, nobody would notice that it was just pressed.
func tap(action: String) -> void:
	await frames(1)
	Input.action_press(action)
	await frames(3)
	Input.action_release(action)
	await frames(3)


func move_mouse_to(place: Vector2) -> void:
	var motion := InputEventMouseMotion.new()
	motion.position = place
	motion.global_position = place
	screen.push_input(motion)
