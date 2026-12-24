extends Node
# PROTOTYPE, throwaway. Never merge this.
# Question: how do players read an Enemy's grid during a fight, in this pixel art style? (issue #153)
# Five looks, switchable with 1-5 or the arrow keys, in the real test Room:   godot --path . -- --host
# Verdict: look 2, above the Enemy, for the first version. Switching between looks stays a possibility for later.
# G changes how the grid grows with an Enemy's strength, because that decides how large a readable grid has to be.

const LOOKS := ["On the body", "Above the Enemy", "Lens at the crosshair", "Corner of the screen", "Sigil on the floor"]
const GROWTHS := [
	"Blocks: a strong Enemy has more 7x7 blocks, an attack fills the block you aim at",
	"Free: one big grid, the 7x7 attack lands on the cell you aim at",
	"Stretched: one big grid, the attack is stretched over all of it",
]
const WEAPONS := ["Lines", "Ring", "Wedge"]
const MODES := [4, 5, 4]
const BLOCK := 7

# name, blocks per side, Patterns in each block, where it stands, where it faces
const CAST := [
	["Weak", 1, [1], Vector2(472, 268), 0.6],
	["Weak", 1, [1], Vector2(506, 282), 2.6],
	["Strong", 1, [3], Vector2(594, 270), 2.0],
	["Elite", 2, [1, 2, 2, 1], Vector2(640, 530), -2.4],
	["Boss", 3, [2, 1, 2, 1, -1, 1, 2, 1, 2], Vector2(500, 530), -0.7],
]
# Stands for a Pattern that no Weapon can fill, only a Light Puzzle.
const RUNE := ["#..#..#", ".#.#.#.", "..###..", "###.###", "..###..", ".#.#.#.", "#..#..#"]

const PLATE := Color(0.06, 0.04, 0.09, 0.8)
const HIDDEN := Color(0.2, 0.15, 0.28)
const NOISE := Color(0.62, 0.55, 0.75)
const REVEALED := Color(0.86, 0.95, 1.0)
const FILLED := Color(1.0, 0.72, 0.15)
const PUZZLE := Color(0.95, 0.3, 0.75)
const SEAM := Color(0.42, 0.33, 0.55)

const REVEAL_SECONDS := 14.0
const FOCUSED_REVEAL_SECONDS := 2.5
const LEFT_ALONE_SECONDS := 8.0

const LIT := "shader_type canvas_item;
render_mode unshaded;
uniform sampler2D line_of_sight : filter_linear, repeat_disable, hint_default_black;
// Lights add up and would bleach the cells. So the grid ignores them, and fades in while the rules say that the Raider sees the Enemy.
void fragment() { COLOR.a *= texture(line_of_sight, SCREEN_UV).r; }"

var look := 1
var growth := 0
var weapon := 0
var mode := 0
var everyone := true
var loose := false
var lantern := true
var stage := 0
var help := true

var game: Node
var raider: Node2D
var grids: Array[Dictionary] = []
var aimed: Dictionary = {}
var under: Node2D
var over: Node2D
var overlay: Node2D
var text: Label
var wide: Node2D
var focused: Node2D
var clock := 0.0


func _process(delta: float) -> void:
	if not is_instance_valid(game):
		game = get_tree().root.find_child("Game", true, false)
		raider = null
		grids.clear()
		return
	if raider == null:
		if game.get_node("Raiders").get_child_count() > 0:
			raider = game.get_node("Raiders").get_child(0)
			set_up()
		return
	clock += delta
	var focus := Input.is_key_pressed(KEY_SHIFT)
	for light in [wide, focused]:
		light.rotation = raider.global_position.angle_to_point(raider.get_global_mouse_position())
	if wide.IsOn != (lantern and not focus):
		wide.IsOn = lantern and not focus
	if focused.IsOn != (lantern and focus):
		focused.IsOn = lantern and focus
	find_aimed()
	for grid in grids:
		live(grid, delta)
	overlay.scale = game.get_viewport().get_canvas_transform().get_scale()
	for drawing in [under, over, overlay]:
		drawing.queue_redraw()
	text.visible = help
	text.text = describe()


func set_up() -> void:
	var room: Node = game.get_node("TestRoom")
	var stalkers: Node = room.get_node("Stalkers")
	for old in stalkers.get_children():
		old.free()
	for index in CAST.size():
		var part: Array = CAST[index]
		var enemy: Node2D = load("res://scenes/stalker.tscn").instantiate()
		enemy.name = "Prototype%d" % index
		enemy.position = part[3]
		enemy.rotation = part[4]
		stalkers.add_child(enemy)
		enemy.set_physics_process(loose)
		enemy.get_node("Figure").scale = Vector2.ONE * part[1]
		enemy.get_node("Collision").scale = Vector2.ONE * part[1]
		# Darker than the Stalker, because two Lights together bleach the placeholder to pure white.
		for part_of_body in ["Figure/Body", "Figure/Head"]:
			enemy.get_node(part_of_body).color = enemy.get_node(part_of_body).color.darkened(0.6)
		grids.append({"enemy": enemy, "name": part[0], "blocks": part[1], "counts": part[2], "hits": 0})
	raider.position = Vector2(585, 400)
	for dummy in room.get_node("Dummies").get_children():
		dummy.get_node("Writing").visible = false

	var lit := ShaderMaterial.new()
	lit.shader = Shader.new()
	lit.shader.code = LIT
	under = Node2D.new()
	over = Node2D.new()
	for drawing in [under, over]:
		drawing.material = lit
	room.add_child(under)
	room.move_child(under, stalkers.get_index())
	room.add_child(over)
	under.draw.connect(draw_under)
	over.draw.connect(draw_over)
	RenderingServer.frame_pre_draw.connect(func():
		lit.set_shader_parameter("line_of_sight",
			load("res://src/Sight/Picture/character.tres").get_shader_parameter("line_of_sight")))

	var layer := CanvasLayer.new()
	layer.layer = 2
	game.add_child(layer)
	overlay = Node2D.new()
	layer.add_child(overlay)
	overlay.draw.connect(draw_overlay)
	text = Label.new()
	text.position = Vector2(10, 8)
	text.add_theme_font_size_override("font_size", 13)
	text.add_theme_constant_override("outline_size", 5)
	text.add_theme_color_override("font_outline_color", Color.BLACK)
	layer.add_child(text)

	wide = lantern_light(55, 9)
	focused = lantern_light(16, 13)
	renew()


func lantern_light(width: float, reach: float) -> Node2D:
	var light: Node2D = load("res://scenes/wall_light_source.tscn").instantiate()
	light.get_node("Sprite").visible = false
	light.WidthInDegrees = width
	light.ReachInTiles = reach
	raider.add_child(light)
	light.IsOn = false
	return light


# ---- the grid itself

func renew() -> void:
	for index in grids.size():
		seed(index * 7 + 5)
		make_patterns(grids[index])
	randomize()
	apply_stage()


func make_patterns(grid: Dictionary) -> void:
	var blocks: int = grid.blocks
	var size := blocks * BLOCK
	var patterns := []
	var rune := []
	for y in BLOCK:
		for x in BLOCK:
			if RUNE[y][x] == "#":
				rune.append(Vector2i(x, y))
	for block in grid.counts.size():
		var corner := Vector2i(block % blocks, block / blocks) * BLOCK
		if grid.counts[block] < 0:
			patterns.append({"cells": rune.map(func(cell): return cell + corner), "puzzle": true})
			continue
		var used := []
		for count in grid.counts[block]:
			var kind := [randi() % 3, 0]
			while used.any(func(other): return other[0] == kind[0]):
				kind[0] = randi() % 3
			kind[1] = randi() % MODES[kind[0]]
			used.append(kind)
			if growth == 1 and blocks > 1:
				corner = Vector2i(randi() % (size - BLOCK + 1), randi() % (size - BLOCK + 1))
			if growth == 2 and blocks > 1:
				if patterns.size() < 2 + blocks:
					patterns.append({"cells": shape(kind[0], kind[1], size), "puzzle": false})
			else:
				patterns.append({"cells": shape(kind[0], kind[1], BLOCK).map(func(cell): return cell + corner), "puzzle": false})
	grid.size = size
	grid.patterns = patterns
	for pattern in patterns:
		pattern.filled = false
	grid.held = false
	grid.missed = {}
	grid.flash = {}
	refresh(grid)
	grid.starts = {}
	grid.settles = {}
	for y in size:
		for x in size:
			grid.starts[Vector2i(x, y)] = randf_range(0, 0.45)
			grid.settles[Vector2i(x, y)] = randf_range(0.5, 0.98)
	grid.reveal = 0.0
	grid.alone = 0.0
	grid.gone = 0.0
	grid.shown = 0.0


# A cell that several Patterns share stays open until all of them are filled, so that what is left has no holes.
func refresh(grid: Dictionary) -> void:
	grid.open = {}
	grid.done = {}
	for pattern in grid.patterns:
		for cell in pattern.cells:
			if pattern.filled:
				grid.done[cell] = true
			else:
				grid.open[cell] = pattern.puzzle or grid.open.get(cell, false)


# The Pattern that this attack fills, or nothing: it must match one whole, fully revealed Pattern, cell by cell.
func match_for(grid: Dictionary, cells: Array) -> Dictionary:
	for pattern in grid.patterns:
		if not pattern.filled and not pattern.puzzle and pattern.cells.size() == cells.size() \
				and pattern.cells.all(func(cell): return cell in cells and is_settled(grid, cell)):
			return pattern
	return {}


# Whether the focused Lantern shines on it. Its reach and width are those of the light itself.
func in_beam(grid: Dictionary, seen: bool) -> bool:
	var to_enemy: Vector2 = grid.enemy.global_position - raider.global_position
	return seen and focused.IsOn and to_enemy.length() <= focused.ReachInTiles * 32 \
		and absf(angle_difference(focused.global_rotation, to_enemy.angle())) <= deg_to_rad(focused.WidthInDegrees / 2)


# The cells of a Weapon's shape in one of its modes, for a square of this size.
func shape(which: int, turned: int, size: int) -> Array:
	var cells := {}
	var mid := size / 2
	match which:
		0:
			for step in [-1, 0, 1]:
				var apart: int = step * roundi(size * (2.0 if turned < 2 else 3.0) / BLOCK)
				for along in size:
					match turned:
						0: cells[Vector2i(along, mid + apart)] = true
						1: cells[Vector2i(mid + apart, along)] = true
						2: cells[Vector2i(along, along + apart)] = true
						3: cells[Vector2i(along, size - 1 - along + apart)] = true
		1:
			var side := roundi(size * 3.0 / BLOCK)
			var far := size - side
			var corner: Vector2i = [Vector2i(0, 0), Vector2i(far, 0), Vector2i(far, far), Vector2i(0, far), Vector2i(far, far) / 2][turned]
			for along in side:
				for cell in [Vector2i(along, 0), Vector2i(along, side - 1), Vector2i(0, along), Vector2i(side - 1, along)]:
					if side <= 3 or (cell.x % (side - 1) != 0 or cell.y % (side - 1) != 0):
						cells[corner + cell] = true
		2:
			for along in size:
				var deep: int = absi(along - mid) + roundi(size * 2.0 / BLOCK)
				if deep < size:
					cells[[Vector2i(along, deep), Vector2i(size - 1 - deep, along), Vector2i(along, size - 1 - deep), Vector2i(deep, along)][turned]] = true
	return cells.keys().filter(func(cell): return cell.x >= 0 and cell.y >= 0 and cell.x < size and cell.y < size)


# Where an attack with the own Weapon would land on this grid now.
func stamp(grid: Dictionary) -> Array:
	if growth == 2 or grid.blocks == 1:
		return shape(weapon, mode, grid.size)
	var spot: Vector2 = (raider.get_global_mouse_position() - grid.enemy.global_position) / (28.0 * grid.blocks) + Vector2.ONE / 2
	spot = spot.clamp(Vector2.ZERO, Vector2.ONE * 0.999)
	var corner := Vector2i(spot * grid.blocks) * BLOCK
	if growth == 1:
		corner = (Vector2i(spot * grid.size) - Vector2i.ONE * 3).clamp(Vector2i.ZERO, Vector2i.ONE * (grid.size - BLOCK))
	return shape(weapon, mode, BLOCK).map(func(cell): return cell + corner)


func is_settled(grid: Dictionary, cell: Vector2i) -> bool:
	return grid.reveal >= grid.settles[cell]


func find_aimed() -> void:
	aimed = {}
	var nearest := INF
	var mouse := raider.get_global_mouse_position()
	for grid in grids:
		var away: float = mouse.distance_to(grid.enemy.global_position) - 14 * grid.blocks
		if away < 12 and away < nearest and grid.shown > 0.3 and grid.gone <= 0:
			nearest = away
			aimed = grid


func live(grid: Dictionary, delta: float) -> void:
	var enemy: Node2D = grid.enemy
	var seen: bool = game.PrototypeSees(raider, enemy)
	grid.held = grid.gone <= 0 and in_beam(grid, seen)
	if grid.held:
		grid.enemy.PrototypeStagger(raider)
	grid.shown = move_toward(grid.shown, 1.0 if seen else 0.0, delta * 5)
	if grid.gone > 0:
		grid.gone -= delta
		if grid.gone <= 0:
			enemy.get_node("Figure").visible = true
			make_patterns(grid)
		return
	grid.alone = 0.0 if same(grid, aimed) or grid.held else grid.alone + delta
	if enemy.PrototypeHits != grid.hits:
		grid.hits = enemy.PrototypeHits
		grid.alone = 0.0
		hit(grid)
	if stage == 0:
		if seen:
			grid.reveal = minf(1, grid.reveal + delta / (FOCUSED_REVEAL_SECONDS if grid.held else REVEAL_SECONDS))
		elif grid.alone > LEFT_ALONE_SECONDS and grid.done.is_empty():
			grid.reveal = maxf(0, grid.reveal - delta / REVEAL_SECONDS)
		if grid.alone > LEFT_ALONE_SECONDS and not grid.done.is_empty():
			next_to_return(grid).filled = false
			refresh(grid)
			grid.alone -= 2
	for fading in [grid.missed, grid.flash]:
		for cell in fading.keys():
			fading[cell] -= delta
			if fading[cell] <= 0:
				fading.erase(cell)


# Damage comes back one whole Pattern at a time.
func next_to_return(grid: Dictionary) -> Dictionary:
	for pattern in grid.patterns:
		if pattern.filled:
			return pattern
	return {}


func hit(grid: Dictionary) -> void:
	var cells := stamp(grid)
	var pattern := match_for(grid, cells)
	for cell in cells:
		(grid.missed if pattern.is_empty() else grid.flash)[cell] = 0.3
	if pattern.is_empty():
		return
	pattern.filled = true
	refresh(grid)
	if grid.open.is_empty():
		grid.gone = 2.0
		grid.enemy.get_node("Figure").visible = false
		grid.enemy.get_node("Figure/DeathSound").play()


# V jumps to a state, so that it can be looked at in peace.
func apply_stage() -> void:
	for grid in grids:
		grid.reveal = [0.0, 0.0, 0.42, 0.75, 1.0, 1.0][stage]
		for index in grid.patterns.size():
			var pattern: Dictionary = grid.patterns[index]
			pattern.filled = stage == 5 and not pattern.puzzle and index < ceili(grid.patterns.size() / 2.0)
		refresh(grid)


# ---- the looks

func shows(grid: Dictionary) -> bool:
	return grid.gone <= 0 and (everyone or same(grid, aimed))


func same(a: Dictionary, b: Dictionary) -> bool:
	return is_same(a, b)


func draw_under() -> void:
	if look == 4:
		for grid in grids:
			if shows(grid):
				draw_grid(under, grid, grid.enemy.get_node("Figure").global_position, sigil_cell(grid), grid.shown)


func draw_over() -> void:
	for grid in grids:
		if not shows(grid):
			continue
		var middle: Vector2 = grid.enemy.get_node("Figure").global_position
		if look == 0:
			draw_grid(over, grid, middle, 4, grid.shown)
		elif look == 4:
			draw_grid(over, grid, middle, sigil_cell(grid), 0.4 * grid.shown, false)


func sigil_cell(grid: Dictionary) -> float:
	return [9, 7, 6][grid.blocks - 1]


func draw_overlay() -> void:
	var view := game.get_viewport()
	var zoom := overlay.scale.x
	var screen := view.get_visible_rect().size / zoom
	var mouse := view.get_mouse_position() / zoom
	if look == 1:
		for grid in grids:
			if shows(grid) and grid.shown > 0:
				var cell: float = [5, 4, 3][grid.blocks - 1]
				var at: Vector2 = view.get_canvas_transform() * grid.enemy.get_node("Figure").global_position / zoom
				at.y -= 14 * grid.blocks + 6 + grid.size * cell / 2
				draw_grid(overlay, grid, at, cell, grid.shown)
	elif look == 2:
		var size: int = BLOCK if aimed.is_empty() else aimed.size
		var cell: float = 8 if aimed.is_empty() else [8, 6, 5][aimed.blocks - 1]
		var half := size * cell / 2 + 2
		var at := mouse + Vector2(half + 14, 0)
		if at.x + half > screen.x:
			at.x = mouse.x - half - 14
		at.y = clampf(at.y, half, screen.y - half)
		if aimed.is_empty():
			draw_weapon(at, cell)
		else:
			draw_grid(overlay, aimed, at, cell, 1.0)
	elif look == 3:
		var at := screen - Vector2(64, 64)
		draw_weapon(at, 8)
		if not aimed.is_empty():
			var cell: float = [12, 8, 6][aimed.blocks - 1]
			draw_grid(overlay, aimed, at - Vector2(44 + aimed.size * cell / 2, aimed.size * cell / 2 - 28), cell, 1.0)
			var middle: Vector2 = view.get_canvas_transform() * aimed.enemy.get_node("Figure").global_position / zoom
			overlay.draw_arc(middle, 14 * aimed.blocks + 4, 0, TAU, 32, Color(FILLED, 0.6), 1)
	# Over an Enemy the grid itself shows where the attack lands, and this would cover it.
	if look != 2 and aimed.is_empty():
		draw_weapon(mouse + Vector2(17, 17), 2)


func draw_weapon(middle: Vector2, cell: float) -> void:
	var corner := (middle - Vector2.ONE * BLOCK * cell / 2).round()
	overlay.draw_rect(Rect2(corner - Vector2.ONE, Vector2.ONE * (BLOCK * cell + 2)), PLATE)
	for spot in shape(weapon, mode, BLOCK):
		overlay.draw_rect(Rect2(corner + Vector2(spot) * cell, Vector2.ONE * (cell - (1 if cell > 3 else 0))), FILLED)


func draw_grid(on: Node2D, grid: Dictionary, middle: Vector2, cell: float, alpha: float, plate := true) -> void:
	var size: int = grid.size
	var corner := (middle - Vector2.ONE * size * cell / 2).round()
	var gap := 1.0 if cell >= 4 else 0.0
	var whole := Rect2(corner - Vector2.ONE, Vector2.ONE * (size * cell + 2 - gap))
	if plate:
		on.draw_rect(whole, Color(PLATE, PLATE.a * alpha))
	if grid.held:
		on.draw_rect(whole.grow(1), Color(1, 0.9, 0.7, alpha), false, 1)
	var flicker := int(clock * 7)
	# The next Pattern to come back blinks.
	var returning: Array = []
	if grid.alone > LEFT_ALONE_SECONDS - 2 and flicker % 2 == 0 and not grid.done.is_empty():
		returning = next_to_return(grid).cells
	for spot in grid.starts:
		var colour := Color.TRANSPARENT
		if is_settled(grid, spot):
			if grid.open.has(spot):
				colour = PUZZLE if grid.open[spot] else REVEALED
			elif grid.done.has(spot):
				colour = FILLED.lerp(REVEALED, 0.7) if spot in returning else FILLED
		elif grid.reveal > grid.starts[spot]:
			colour = NOISE if hash(Vector3i(spot.x, spot.y, flicker)) % 5 < 3 else HIDDEN
		else:
			colour = HIDDEN
		if grid.flash.has(spot):
			colour = FILLED.lerp(Color.WHITE, grid.flash[spot])
		if grid.missed.has(spot):
			colour = colour.lerp(Color(0.8, 0.2, 0.15), 0.6) if colour.a > 0 else Color(0.8, 0.2, 0.15, 0.6)
		if colour.a > 0:
			on.draw_rect(Rect2(corner + Vector2(spot) * cell, Vector2.ONE * (cell - gap)), Color(colour, colour.a * alpha))
	if growth == 0 and plate:
		for seam in range(1, grid.blocks):
			var along := seam * BLOCK * cell - gap
			on.draw_rect(Rect2(corner + Vector2(along, 0), Vector2(1, size * cell - gap)), Color(SEAM, alpha))
			on.draw_rect(Rect2(corner + Vector2(0, along), Vector2(size * cell - gap, 1)), Color(SEAM, alpha))
	if same(grid, aimed):
		draw_ghost(on, grid, corner, cell, gap, alpha)


# Where the attack would land: all of it bright if it matches a whole Pattern, else all of it faint.
func draw_ghost(on: Node2D, grid: Dictionary, corner: Vector2, cell: float, gap: float, alpha: float) -> void:
	var pulse := 0.65 + 0.35 * sin(clock * 8)
	var cells := stamp(grid)
	var fits := not match_for(grid, cells).is_empty()
	for spot in cells:
		var box := Rect2(corner + Vector2(spot) * cell, Vector2.ONE * (cell - gap))
		if fits:
			on.draw_rect(box, Color(FILLED, pulse * alpha))
			# Its middle stays white, so that it differs from a filled cell.
			on.draw_rect(box.grow(-maxf(1, floorf(cell / 4))), Color(REVEALED, alpha))
		else:
			on.draw_rect(box, Color(FILLED, 0.32 * alpha))


# ---- keys

func _input(event: InputEvent) -> void:
	if raider == null or not is_instance_valid(raider):
		return
	if event is InputEventMouseButton and event.pressed:
		match event.button_index:
			MOUSE_BUTTON_RIGHT: mode = (mode + 1) % MODES[weapon]
			MOUSE_BUTTON_WHEEL_UP: pick(weapon + 1)
			MOUSE_BUTTON_WHEEL_DOWN: pick(weapon - 1)
	if event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_1, KEY_2, KEY_3, KEY_4, KEY_5: look = event.physical_keycode - KEY_1
			KEY_RIGHT: look = (look + 1) % LOOKS.size()
			KEY_LEFT: look = posmod(look - 1, LOOKS.size())
			KEY_TAB: pick(weapon + 1)
			KEY_G:
				growth = (growth + 1) % GROWTHS.size()
				renew()
			KEY_V:
				stage = (stage + 1) % 6
				apply_stage()
			KEY_R:
				stage = 0
				renew()
			KEY_T: everyone = not everyone
			KEY_Q: lantern = not lantern
			KEY_H: help = not help
			KEY_P:
				loose = not loose
				for grid in grids:
					grid.enemy.set_physics_process(loose)


func pick(which: int) -> void:
	weapon = posmod(which, WEAPONS.size())
	mode = 0


func describe() -> String:
	var left := ""
	if not aimed.is_empty():
		var open: Array = aimed.patterns.filter(func(pattern): return not pattern.filled)
		left = "   Aiming at: %s, %dx%d, %d of %d Patterns left" % [aimed.name, aimed.size, aimed.size, open.size(), aimed.patterns.size()]
	return "\n".join([
		"PROTOTYPE   < %d: %s >   (1-5 or arrow keys)" % [look + 1, LOOKS[look]],
		"G  how it grows: %s" % GROWTHS[growth],
		"V  state: %s     R  start over" % ["live", "hidden by the Ward", "being revealed", "almost revealed", "revealed", "half damaged"][stage],
		"Wheel/Tab  Weapon: %s     Right click  mode: %d of %d%s" % [WEAPONS[weapon], mode + 1, MODES[weapon], left],
		"T  grids shown: %s     Q  Lantern: %s, Shift focuses it and Staggers     P  Stalkers: %s     H  hide this" % [
			"all" if everyone else "only the one you aim at", "on" if lantern else "off", "loose" if loose else "frozen"],
	])
