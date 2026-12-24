extends Node
# PROTOTYPE, throwaway. Saves pictures of the looks:  godot --path . --resolution 1920x1080 res://prototype/pictures.tscn -- --host
# PICTURES=1_,g2 takes only those whose names start so; PICTURES=fire only fires at the Strong one.
# The game runs in its own viewport, so that the mouse can be anywhere without moving the real one.

var screen := SubViewport.new()
var aim_at := Vector2(500, 530)


func _ready() -> void:
	screen.size = get_window().size
	screen.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	screen.add_child(load("res://scenes/main.tscn").instantiate())
	add_child(screen)
	var proto := get_node("/root/Prototype")
	while proto.raider == null or proto.grids.is_empty():
		await get_tree().process_frame
	await get_tree().create_timer(0.5).timeout
	var only := OS.get_environment("PICTURES").split(",", false)
	# name, look, growth, stage, weapon, mode, aim
	var boss := Vector2(510, 508)
	var strong := Vector2(594, 270)
	var weak := Vector2(506, 282)
	var elite := Vector2(652, 540)
	for shot in [
		["1_body_revealed", 0, 0, 4, 1, 0, boss], ["1_body_noise", 0, 0, 2, 1, 0, strong], ["1_body_damaged", 0, 0, 5, 0, 2, strong],
		["1_body_hidden", 0, 0, 1, 1, 0, boss], ["1_body_almost", 0, 0, 3, 1, 0, boss], ["1_body_boss_damaged", 0, 0, 5, 1, 0, boss],
		["2_above_revealed", 1, 0, 4, 1, 0, boss], ["2_above_damaged", 1, 0, 5, 0, 0, strong], ["2_above_noise", 1, 0, 2, 0, 0, strong],
		["3_lens_boss", 2, 0, 5, 1, 0, boss], ["3_lens_weak", 2, 0, 4, 2, 0, weak], ["3_lens_elite", 2, 0, 4, 1, 0, elite],
		["4_corner_boss", 3, 0, 5, 1, 0, boss], ["4_corner_strong", 3, 0, 4, 0, 2, strong],
		["5_sigil_revealed", 4, 0, 4, 1, 0, boss], ["5_sigil_noise", 4, 0, 2, 1, 0, strong], ["5_sigil_damaged", 4, 0, 5, 0, 2, strong],
		["g2_free_body", 0, 1, 4, 1, 0, boss], ["g3_stretched_body", 0, 2, 4, 1, 0, boss],
	]:
		if not only.is_empty() and not Array(only).any(func(start): return shot[0].begins_with(start)):
			continue
		proto.look = shot[1]
		proto.growth = shot[2]
		proto.stage = shot[3]
		proto.weapon = shot[4]
		proto.mode = shot[5]
		aim_at = shot[6]
		proto.renew()
		await get_tree().create_timer(0.35).timeout
		await RenderingServer.frame_post_draw
		screen.get_texture().get_image().save_png("res://prototype/pictures/%s.png" % shot[0])
	if only.is_empty() or only.has("fire"):
		await check_fire(proto, strong)
	if only.is_empty() or only.has("hold"):
		await check_hold(proto, strong)
	get_tree().quit()


# All 13 shapes, once each, at the strong one: exactly its three Patterns may take damage, each from one attack.
func check_fire(proto: Node, strong: Vector2) -> void:
	proto.growth = 0
	proto.stage = 0
	proto.renew()
	var grid: Dictionary = proto.grids[2]
	grid.reveal = 1.0
	aim_at = strong
	await get_tree().create_timer(0.4).timeout
	for which in 3:
		for turned in proto.MODES[which]:
			proto.weapon = which
			proto.mode = turned
			var fits: bool = not proto.match_for(grid, proto.stamp(grid)).is_empty()
			var before: int = grid.patterns.filter(func(pattern): return pattern.filled).size()
			for down in [true, false]:
				var event := InputEventAction.new()
				event.action = "fire"
				event.pressed = down
				Input.parse_input_event(event)
				await get_tree().create_timer(0.1).timeout
			await get_tree().create_timer(0.3).timeout
			var after: int = grid.patterns.filter(func(pattern): return pattern.filled).size()
			print("PROTO fire %s %d: fits %s, Patterns filled %d -> %d, hits %d, defeated %s" % [proto.WEAPONS[which], turned, fits, before, after, grid.hits, grid.gone > 0])
			if grid.gone > 0:
				return


# Only the strong one is loose. In the focused beam it may not move; once the beam is gone it does.
func check_hold(proto: Node, strong: Vector2) -> void:
	proto.growth = 0
	proto.stage = 0
	proto.renew()
	var enemy: Node2D = proto.grids[2].enemy
	await get_tree().create_timer(2.2).timeout
	aim_at = enemy.global_position
	hold_shift(true)
	await get_tree().create_timer(0.4).timeout
	enemy.set_physics_process(true)
	for held in [true, false]:
		hold_shift(held)
		var from := enemy.global_position
		for step in 4:
			await get_tree().create_timer(0.5).timeout
			print("PROTO hold beam %s: %s, moved %.0f px, revealed %.2f" % [held, enemy.State, from.distance_to(enemy.global_position), proto.grids[2].reveal])
	enemy.set_physics_process(false)


func hold_shift(down: bool) -> void:
	var event := InputEventKey.new()
	event.keycode = KEY_SHIFT
	event.physical_keycode = KEY_SHIFT
	event.pressed = down
	Input.parse_input_event(event)


func _process(_delta: float) -> void:
	var motion := InputEventMouseMotion.new()
	motion.position = screen.get_canvas_transform() * aim_at
	screen.push_input(motion)
