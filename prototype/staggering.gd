extends Node
# PROTOTYPE, throwaway. Never merge this.
# Question: how does Staggering an Enemy feel good without being overpowered? (issue #163)
#   prototype\play.cmd   builds it and starts it
# Keys 1 to 5 change what the beam of a focused Lantern does to an Enemy. The sword is the same in all of them.
# The arrow keys change single values. All keys are on the screen.
# Rough stand-ins, because other tickets decide them: the sword (#166), what an attack fills (#165), regeneration (#157).

const TILE := 32.0
const BLOCK := 7

const KINDS := {
	"Weak": [1, [1], 1.0],
	"Strong": [1, [2], 1.15],
	"Elite": [2, [1, 1, 1, 1], 1.35],
	"Boss": [3, [1, 0, 1, 1, 1, 1, 0, 1, 1], 1.8],
}
const CASTS := [["Weak"], ["Strong"], ["Weak", "Weak", "Strong"], ["Strong", "Strong", "Strong"], ["Elite"], ["Elite", "Weak", "Weak"], ["Boss"]]
const SPOTS := [Vector2(850, 600), Vector2(460, 640), Vector2(850, 250)]

const VERSIONS := [
	["Slow motion", "The Enemy barely moves while your beam is on it. Its growl and lunge are slow too.", {"slow": 10}],
	["Freeze", "The beam stops the Enemy completely. When you let go, it goes on at once.", {}],
	["Grip", "The Enemy gets slower and slower until it stands still. Let go, and it speeds up again.", {"slow": 60, "hold": 2.0}],
	["Break", "Hold the beam until the white ring is full. The Enemy is then Staggered, and you can let go.", {"slow": 30, "hold": 1.5, "stagger": 1.5}],
	["Struggle", "The shaking grows until the Enemy breaks free and attacks. Let go in time!", {"slow": 5, "hold": 2.5}],
]

# Each value one can change: its name, what it can be, its unit, and the versions that use it.
const ALL := [0, 1, 2, 3, 4]
const KNOBS := [
	["slow", "Enemy speed in the beam", [5, 10, 20, 30, 45, 60, 80], "%", [0, 2, 3, 4]],
	["hold", "Holding time until it happens", [1.0, 1.5, 2.0, 2.5, 3.0, 4.0], " s", [2, 3, 4]],
	["stagger", "Stagger time", [0.5, 1.0, 1.5, 2.0, 3.0], " s", [3]],
	["reach", "Beam length", [3.0, 4.0, 5.0, 6.0, 7.0, 9.0, 13.0], " tiles", ALL],
	["width", "Beam width", [16.0, 24.0, 32.0, 45.0, 60.0, 80.0], " degrees", ALL],
	["shake", "Beam shakes", [0, 1, 2, 3], ["not", "a little", "clearly", "strongly"], ALL],
	["lamp_reach", "Lamp length", [9.0, 12.0, 15.0, 18.0, 24.0], " tiles", ALL],
	["lamp_width", "Lamp width", [70.0, 90.0, 110.0, 140.0], " degrees", ALL],
	["core", "Enemies stay 3 tiles away from the lamp", [0, 1], ["no", "yes"], ALL],
]
# Once it is Broken, and once it has torn itself free.
const NO_BREAK_SECONDS := 3.0
const FREE_SECONDS := 2.0

# The white pulse on an Enemy in the beam: how see-through at its weakest and strongest, and how long one takes.
const PULSE_FROM := 0.05
const PULSE_TO := 0.2
const PULSE_SECONDS := 1.5

const PLATE := Color(0.06, 0.04, 0.09, 0.8)
const HIDDEN := Color(0.2, 0.15, 0.28)
const NOISE := Color(0.62, 0.55, 0.75)
const REVEALED := Color(0.86, 0.95, 1.0)
const FILLED := Color(1.0, 0.72, 0.15)
const SEAM := Color(0.42, 0.33, 0.55)
const VIOLET := Color(0.72, 0.35, 1.0)
const FRIEND := Color(0.35, 0.75, 1.0)

const REVEAL_SECONDS := 14.0
const FOCUSED_REVEAL_SECONDS := 2.5
const LEFT_ALONE_SECONDS := 8.0
const FLINCH_SECONDS := 0.15
const SWORD_CELLS := 4

# Warm like fire, and the beam a little lighter.
const LAMP_COLOUR := Color(1.0, 0.68, 0.38)
const BEAM_COLOUR := Color(1.0, 0.75, 0.47)
# In degrees to either side, for each value of "The beam shakes".
const SWAY := [0.0, 2.0, 5.0, 9.0]
const JITTER := [0.0, 0.7, 1.5, 2.5]

const SWING_EVERY := 0.5
const SWING_SECONDS := 0.2
const SWING_ARC := deg_to_rad(130)
const SWING_REACH := 2.0 * TILE

var values := {"slow": 10, "hold": 2.0, "stagger": 1.5, "reach": 7.0, "width": 45.0, "shake": 2, "lamp_reach": 18.0, "lamp_width": 110.0, "core": 1}
var version := 0
var chosen := 0
var cast := 1
var sword := true
var friend_does := 0
var lantern := true
var room_light := false
var help := true

var game: Node
var raider: Node2D
var grids: Array[Dictionary] = []
var over: Node2D
var overlay: Node2D
var text: Label
var title: Label
var look_for: Label
var broken: AudioStreamPlayer
var freed: AudioStreamPlayer
var wide: Node2D
var focused: Node2D
var glow: Node2D
var swoosh: AudioStreamPlayer
var hum: AudioStreamPlayer
var clock := 0.0
var born := 0
var waiting := -1.0

var swing_left := 0.0
var swing_wait := 0.0
var swing_side := 1
var swing_hit := []

var friend_at := Vector2.ZERO
var friend_aim := 0.0
var friend_beam: Node2D
var friend_wait := 0.0
var bolt := []

var fight := {}
var results: Array[String] = []

# Plays by itself without a window, to check that each version works:   PROTOTYPE_AUTOPLAY=1 godot --headless --fixed-fps 60 --path . -- --host
var autoplay := OS.has_environment("PROTOTYPE_AUTOPLAY")


func _ready() -> void:
	load_version(0)


func load_version(which: int) -> void:
	version = which
	values.merge(VERSIONS[which][2], true)
	chosen = 0
	renew()


func _physics_process(delta: float) -> void:
	if not is_instance_valid(game):
		game = get_tree().root.find_child("Game", true, false)
		raider = null
		grids.clear()
		return
	if not is_instance_valid(raider):
		if game.get_node("Raiders").get_child_count() > 0:
			raider = game.get_node("Raiders").get_child(0)
			set_up()
		return
	clock += delta
	if autoplay:
		play_by_itself()
	var focus := lantern and Input.is_key_pressed(KEY_SHIFT) or autoplay and bot_focuses
	switch(wide, lantern and not focus)
	switch(focused, focus)
	switch(glow, lantern)
	if hum.playing != focus:
		hum.playing = focus
	raider.PrototypeSpeed = 0.5 if focus else 1.0
	raider.PrototypeFiresShots = not sword and not focus
	for light in [wide, focused]:
		light.rotation = raider.Aim
	focused.rotation += beam_shake()
	move_friend(delta)
	swing(delta, focus)
	for grid in grids:
		live(grid, delta)
	if waiting > 0:
		waiting -= delta
		if waiting <= 0:
			renew()
	count_fight(delta)


func _process(_delta: float) -> void:
	if not is_instance_valid(raider) or not is_instance_valid(over):
		return
	for grid in grids:
		vibrate(grid)
	overlay.scale = game.get_viewport().get_canvas_transform().get_scale()
	over.queue_redraw()
	overlay.queue_redraw()
	text.visible = help
	text.text = describe()
	title.text = "%d  %s" % [version + 1, VERSIONS[version][0]]
	look_for.text = "Look for: %s" % VERSIONS[version][1]
	if OS.has_environment("PROTOTYPE_PICTURES"):
		take_pictures()


# How far the beam is off from where the Raider aims: a slow, irregular sway and a fast jitter.
func beam_shake() -> float:
	var sway := 0.6 * sin(clock * 3.1) + 0.4 * sin(clock * 7.3 + 1.3)
	var more := 1.0
	if version == 4:
		for grid in grids:
			if grid.alive and grid.held:
				more = maxf(more, 1 + 2.5 * grid.strain)
	return deg_to_rad(sway * SWAY[values.shake] + randf_range(-1, 1) * JITTER[values.shake] * more)


# An Enemy in a beam trembles, as if the Light had it in its grip. Only what one sees of it, not its body.
func vibrate(grid: Dictionary) -> void:
	if not is_instance_valid(grid.enemy):
		return
	var by := Vector2.ZERO
	if grid.alive and grid.tremble > 0:
		var beat := int(clock * 30)
		if grid.get("beat", -1) == beat:
			return
		grid.beat = beat
		by = Vector2.from_angle(randf() * TAU) * grid.tremble
	for part in ["Figure/Body", "Figure/Head"]:
		grid.enemy.get_node(part).position = by


# A white, see-through copy of its body that pulses.
func draw_grip(grid: Dictionary) -> void:
	var body: Polygon2D = grid.enemy.get_node("Figure/Body")
	over.draw_set_transform_matrix(body.global_transform)
	over.draw_colored_polygon(body.polygon, Color(1, 1, 1, lerpf(PULSE_FROM, PULSE_TO, 0.5 + 0.5 * sin(clock * TAU / PULSE_SECONDS)) * grid.white * grid.shown))
	over.draw_set_transform_matrix(Transform2D.IDENTITY)


func switch(light: Node2D, on: bool) -> void:
	if light.IsOn != on:
		light.IsOn = on


func set_up() -> void:
	var room: Node = game.get_node("TestRoom")
	for old in room.get_node("Stalkers").get_children():
		old.free()
	for dummy in room.get_node("Dummies").get_children():
		dummy.free()
	# A layer of its own, or Darkness would hide the swing.
	var above := CanvasLayer.new()
	above.layer = 1
	above.follow_viewport_enabled = true
	game.add_child(above)
	over = Node2D.new()
	above.add_child(over)
	over.draw.connect(draw_over)

	var layer := CanvasLayer.new()
	layer.layer = 2
	game.add_child(layer)
	overlay = Node2D.new()
	layer.add_child(overlay)
	overlay.draw.connect(draw_overlay)
	text = make_label(layer, 12)
	text.position = Vector2(10, 70)
	title = make_label(layer, 26)
	look_for = make_label(layer, 15)
	for line in [title, look_for]:
		line.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
		line.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	title.offset_top = 2
	look_for.offset_top = 38

	wide = make_light(raider, values.lamp_width, values.lamp_reach)
	wide.energy *= 1.5
	focused = make_light(raider, values.width, values.reach)
	glow = make_light(raider, 360, 1)
	glow.energy *= 0.5
	friend_beam = make_light(room, values.width, values.reach)
	# Bright, so that one sees how far they reach.
	for light in [wide, glow]:
		light.color = LAMP_COLOUR
	for light in [focused, friend_beam]:
		light.color = BEAM_COLOUR
	focused.energy *= 2
	friend_beam.energy *= 2
	swoosh = AudioStreamPlayer.new()
	swoosh.stream = make_sound(0.2, "swoosh")
	swoosh.volume_db = -8
	hum = AudioStreamPlayer.new()
	hum.stream = make_sound(1.0, "hum")
	hum.volume_db = -14
	broken = AudioStreamPlayer.new()
	broken.stream = make_sound(0.45, "broken")
	freed = AudioStreamPlayer.new()
	freed.stream = make_sound(0.5, "freed")
	for sound in [swoosh, hum, broken, freed]:
		game.add_child(sound)
	apply_room()
	renew()


func make_label(layer: Node, size: int) -> Label:
	var label := Label.new()
	label.add_theme_font_size_override("font_size", size)
	label.add_theme_constant_override("outline_size", 5)
	label.add_theme_color_override("font_outline_color", Color.BLACK)
	layer.add_child(label)
	return label


func make_light(parent: Node, width: float, reach: float) -> Node2D:
	var light: Node2D = load("res://scenes/wall_light_source.tscn").instantiate()
	light.get_node("Sprite").visible = false
	light.PrototypeFadesToTheSides = width < 360
	light.WidthInDegrees = width
	light.ReachInTiles = reach
	light.set("HurtRadiusInTiles", 0.0)
	light.set("HurtPerSecondAtCentre", 0.0)
	parent.add_child(light)
	light.IsOn = false
	return light


func apply_room() -> void:
	game.get_node("TestRoom/LightSources/AlwaysOn").IsOn = room_light
	# Enemies shun it as they shun a Hurt Radius today, but it does not hurt them.
	wide.set("HurtRadiusInTiles", 3.0 if values.core else 0.0)
	wide.set("HurtPerSecondAtCentre", 1.0 if values.core else 0.0)
	fit(wide, values.lamp_reach, values.lamp_width)
	for beam in [focused, friend_beam]:
		fit(beam, values.reach, values.width)


func fit(light: Node2D, reach: float, width: float) -> void:
	if light.ReachInTiles != reach or light.WidthInDegrees != width:
		light.ReachInTiles = reach
		light.WidthInDegrees = width


# Rough stand-ins: a short swoosh for the sword, and a steady "brrr" for the beam.
func make_sound(seconds: float, kind: String) -> AudioStreamWAV:
	var rate := 22050
	var data := PackedByteArray()
	data.resize(int(seconds * rate) * 2)
	var smooth := 0.0
	for at in int(seconds * rate):
		var time := at / float(rate)
		var share := time / seconds
		var value := 0.0
		if kind == "hum":
			# Whole numbers of waves per second, so that it loops without a click.
			value = sin(TAU * 70 * time) * (0.55 + 0.45 * signf(sin(TAU * 24 * time))) * 0.7 + sin(TAU * 140 * time) * 0.2
		elif kind == "broken":
			# A blow with a clear ring to it.
			value = (sin(TAU * 660 * time) * 0.45 + sin(TAU * 990 * time) * 0.25 + sin(TAU * 90 * time) * 0.6 * (1 - share)) * pow(1 - share, 2)
		elif kind == "freed":
			smooth = lerpf(smooth, randf_range(-1, 1), 0.25)
			value = (smooth * 1.6 + sin(TAU * (300 - 420 * time) * time) * 0.6) * pow(1 - share, 1.5)
		else:
			smooth = lerpf(smooth, randf_range(-1, 1), lerpf(0.5, 0.12, share))
			value = smooth * sin(PI * share) * 1.6
		data.encode_s16(at * 2, int(clampf(value, -1, 1) * 32000))
	var sound := AudioStreamWAV.new()
	sound.format = AudioStreamWAV.FORMAT_16_BITS
	sound.mix_rate = rate
	sound.data = data
	if kind == "hum":
		sound.loop_mode = AudioStreamWAV.LOOP_FORWARD
		sound.loop_end = data.size() / 2
	return sound


# ---- Enemies

func renew() -> void:
	waiting = -1
	if not is_instance_valid(raider):
		return
	apply_room()
	for grid in grids:
		if is_instance_valid(grid.enemy):
			if grid.alive:
				grid.enemy.PrototypeDie()
			grid.enemy.queue_free()
	grids.clear()
	# The furthest spots first, so that none starts on top of the Raider.
	var spots := SPOTS.duplicate()
	spots.sort_custom(func(a, b): return raider.position.distance_to(a) > raider.position.distance_to(b))
	for index in CASTS[cast].size():
		add_enemy(CASTS[cast][index], spots[index])
	fight = {"seconds": 0.0, "hits": 0, "staggers": 0, "freed": 0, "strikes": raider.PrototypeStrikes, "begun": false}


func add_enemy(kind: String, at: Vector2) -> void:
	var enemy: Node2D = load("res://scenes/stalker.tscn").instantiate()
	born += 1
	enemy.name = "Prototype%d" % born
	enemy.position = at
	enemy.rotation = at.angle_to_point(raider.position)
	game.get_node("TestRoom/Stalkers").add_child(enemy)
	enemy.get_node("Figure").scale = Vector2.ONE * KINDS[kind][2]
	# Darker than the Stalker, because strong Light bleaches the placeholder and hides the white pulse.
	for part in ["Figure/Body", "Figure/Head"]:
		enemy.get_node(part).color = enemy.get_node(part).color.darkened(0.3)
	var grid := {"enemy": enemy, "kind": kind, "blocks": KINDS[kind][0], "alive": true, "shown": 0.0, "held": false,
		"reveal": 0.0, "alone": 0.0, "done": {}, "flash": {}, "patterns": [], "starts": {}, "settles": {},
		"staggered": 0.0, "of": 1.0, "immune": 0.0, "strain": 0.0, "time": 1.0, "tremble": 0.0, "white": 0.0, "burst": 0.0, "word": "", "word_left": 0.0}
	grid.size = grid.blocks * BLOCK
	for block in KINDS[kind][1].size():
		var used := []
		for count in KINDS[kind][1][block]:
			var which := randi() % 3
			while which in used:
				which = randi() % 3
			used.append(which)
			var cells := shape(which, randi() % 4)
			# From one corner to the other, so that hits fill it like slashes.
			cells.sort_custom(func(a, b): return a.x + a.y < b.x + b.y or a.x + a.y == b.x + b.y and a.x < b.x)
			var corner := Vector2i(block % grid.blocks, block / grid.blocks) * BLOCK
			grid.patterns.append({"cells": cells.map(func(cell): return cell + corner), "complete": false})
	for y in grid.size:
		for x in grid.size:
			grid.starts[Vector2i(x, y)] = randf_range(0, 0.45)
			grid.settles[Vector2i(x, y)] = randf_range(0.5, 0.98)
	grids.append(grid)
	enemy.PrototypeOnHit = func(): hit(grid, raider, 2)


# Lines, a ring or a wedge, each turned in four ways, in 7x7 cells.
func shape(which: int, turned: int) -> Array:
	var cells := {}
	match which:
		0:
			for along in BLOCK:
				for apart in [-1, 1]:
					match turned:
						0: cells[Vector2i(along, 3 + 2 * apart)] = true
						1: cells[Vector2i(3 + 2 * apart, along)] = true
						2: cells[Vector2i(along, along + 2 * apart)] = true
						3: cells[Vector2i(along, 6 - along + 2 * apart)] = true
		1:
			for along in range(1, 4):
				for cell in [Vector2i(along, 0), Vector2i(along, 4), Vector2i(0, along), Vector2i(4, along)]:
					cells[cell + Vector2i(2 * (turned % 2), 2 * (turned / 2))] = true
		2:
			for along in BLOCK:
				var deep := absi(along - 3) + 1
				cells[[Vector2i(along, deep), Vector2i(6 - deep, along), Vector2i(along, 6 - deep), Vector2i(deep, along)][turned]] = true
	return cells.keys().filter(func(cell): return cell.x >= 0 and cell.y >= 0 and cell.x < BLOCK and cell.y < BLOCK)


func is_settled(grid: Dictionary, cell: Vector2i) -> bool:
	return grid.reveal >= grid.settles[cell]


func has_open_cell(grid: Dictionary) -> bool:
	return grid.patterns.any(func(pattern):
		return pattern.cells.any(func(cell): return not grid.done.has(cell) and is_settled(grid, cell)))


func is_on(light: Node2D, enemy: Node2D) -> bool:
	var to_enemy: Vector2 = enemy.global_position - light.global_position
	# It is enough that the beam touches its body, not only its middle.
	var body: float = asin(minf(1, 14 / maxf(14, to_enemy.length())))
	return light.IsOn and to_enemy.length() <= light.ReachInTiles * TILE + 14 \
		and absf(angle_difference(light.global_rotation, to_enemy.angle())) <= deg_to_rad(light.WidthInDegrees / 2) + body \
		and game.PrototypeIsClear(light.global_position, enemy.global_position)


func live(grid: Dictionary, delta: float) -> void:
	if not grid.alive:
		return
	var enemy: Node2D = grid.enemy
	var seen: bool = game.PrototypeSees(raider, enemy)
	var beams := [focused, friend_beam].filter(func(light): return is_on(light, enemy)).size()
	grid.held = beams > 0
	grid.shown = move_toward(grid.shown, 1.0 if seen else 0.0, delta * 5)
	grid.staggered = maxf(0, grid.staggered - delta)
	if grid.staggered <= 0:
		grid.immune = maxf(0, grid.immune - delta)
	grip(grid, delta)
	grid.word_left -= delta
	grid.alone = 0.0 if grid.held else grid.alone + delta
	if grid.held:
		grid.reveal = minf(1, grid.reveal + beams * delta / FOCUSED_REVEAL_SECONDS)
	elif seen:
		grid.reveal = minf(1, grid.reveal + delta / REVEAL_SECONDS)
	elif grid.alone > LEFT_ALONE_SECONDS:
		if grid.done.is_empty():
			grid.reveal = maxf(0, grid.reveal - delta / REVEAL_SECONDS)
		else:
			grid.alone -= 0.4
			grid.done.erase(grid.done.keys().back())
			for pattern in grid.patterns:
				pattern.complete = pattern.cells.all(func(cell): return grid.done.has(cell))
	for cell in grid.flash.keys():
		grid.flash[cell] -= delta
		if grid.flash[cell] <= 0:
			grid.flash.erase(cell)


# ---- what the beam does: this is what the prototype is about

# Strain goes from 0 to 1 the longer a beam holds it, and back once it is let go. Each version makes something else of it.
func grip(grid: Dictionary, delta: float) -> void:
	var enemy: Node2D = grid.enemy
	var slow: float = values.slow / 100.0
	var gain: float = delta / values.hold
	var held: bool = grid.held and not (version == 4 and grid.immune > 0)
	# The white pulse only tells that the beam has it. What grows with the hold is the trembling.
	grid.white = move_toward(grid.white, 1.0 if held else 0.0, delta * 5)
	grid.time = 1.0
	grid.tremble = 0.0
	grid.burst = maxf(0, grid.burst - delta)
	match version:
		0:
			if held:
				hold_it(grid, slow, 1.5)
		1:
			if held:
				hold_it(grid, 0.0, 1.0)
		2:
			grid.strain = clampf(grid.strain + (gain if held else -delta), 0, 1)
			if held:
				hold_it(grid, lerpf(slow, 0, grid.strain), lerpf(0.4, 2.5, grid.strain))
			elif grid.strain > 0:
				hold_it(grid, 1 - grid.strain, 2.5 * grid.strain)
		3:
			if grid.staggered <= 0:
				grid.strain = clampf(grid.strain + (gain if held and grid.immune <= 0 else -delta / 3), 0, 1)
				if held:
					hold_it(grid, slow, 1.5)
				if grid.strain >= 1:
					grid.strain = 0.0
					grid.staggered = values.stagger
					grid.of = values.stagger
					grid.immune = NO_BREAK_SECONDS
					fight.staggers += 1
					enemy.PrototypeStagger(raider, values.stagger, 1)
					broken.play()
					say(grid, "Staggered")
		4:
			grid.strain = clampf(grid.strain + (gain if held else -delta / 1.5), 0, 1)
			if grid.strain >= 1:
				grid.strain = 0.0
				grid.immune = FREE_SECONDS
				grid.burst = 0.4
				fight.freed += 1
				enemy.PrototypeStrikeSoon()
				freed.play()
				say(grid, "breaks free!")
			elif held:
				hold_it(grid, slow, lerpf(0.6, 4.5, grid.strain * grid.strain))
	enemy.PrototypeTime = grid.time


func hold_it(grid: Dictionary, time: float, tremble: float) -> void:
	grid.time = time
	grid.tremble = tremble


# The sword is the same in all versions: a hit fills cells and makes the Enemy flinch, but never Staggers it.
func hit(grid: Dictionary, by: Node2D, cells: int) -> void:
	if not grid.alive:
		return
	fight.hits += 1
	grid.alone = 0.0
	var filled := fill(grid, cells)
	for pattern in grid.patterns:
		if not pattern.complete and pattern.cells.all(func(cell): return grid.done.has(cell)):
			pattern.complete = true
			for cell in pattern.cells:
				grid.flash[cell] = 0.5
	if grid.patterns.all(func(pattern): return pattern.complete):
		die(grid)
	elif filled > 0 and grid.staggered <= 0:
		grid.enemy.PrototypeFlinch(by, FLINCH_SECONDS)
	else:
		grid.enemy.PrototypeShrugOff(by)
		if filled == 0:
			say(grid, "hidden by the Ward")


func say(grid: Dictionary, word: String) -> void:
	grid.word = word
	grid.word_left = 0.6


# The next cells of the first Pattern that has any open, revealed ones. No aiming, so that only the Stagger is judged.
func fill(grid: Dictionary, most: int) -> int:
	for pattern in grid.patterns:
		var open: Array = pattern.cells.filter(func(cell): return not grid.done.has(cell) and is_settled(grid, cell))
		if not open.is_empty():
			for cell in open.slice(0, most):
				grid.done[cell] = true
				grid.flash[cell] = 0.3
			return mini(most, open.size())
	return 0


func die(grid: Dictionary) -> void:
	grid.alive = false
	grid.enemy.PrototypeDie()
	if grids.all(func(other): return not other.alive):
		var strikes: int = raider.PrototypeStrikes - fight.strikes
		results = ["%s, %s: %.0f s, %d sword hits, %d Strikes taken" % [
			VERSIONS[version][0], "+".join(CASTS[cast]), fight.seconds, fight.hits, strikes]]
		if autoplay:
			print("RESULT ", results[0], ", Staggered ", fight.staggers, ", broke free ", fight.freed)
		fight.begun = false
		waiting = 2.5


func count_fight(delta: float) -> void:
	var alive := grids.filter(func(grid): return grid.alive)
	if alive.is_empty():
		return
	fight.begun = fight.begun or alive.any(func(grid): return grid.reveal > 0.1)
	if fight.begun:
		fight.seconds += delta


# ---- the sword

func swing(delta: float, focus: bool) -> void:
	swing_wait -= delta
	var held := Input.is_action_pressed("fire")
	if sword and held and not focus and swing_wait <= 0 and not raider.IsDowned and not game.IsMenuOpen:
		swing_wait = SWING_EVERY
		swing_left = SWING_SECONDS
		swing_side = -swing_side
		swing_hit = []
		raider.get_node("Figure").ShowFiring()
		swoosh.pitch_scale = randf_range(0.9, 1.15)
		swoosh.play()
	if swing_left <= 0:
		return
	for grid in grids:
		if grid.alive and not grid in swing_hit and is_swept(grid.enemy):
			swing_hit.append(grid)
			hit(grid, raider, SWORD_CELLS)
	swing_left -= delta


func swept() -> float:
	return clampf(1 - swing_left / SWING_SECONDS + 0.15, 0, 1)


func is_swept(enemy: Node2D) -> bool:
	var to_enemy: Vector2 = enemy.global_position - raider.global_position
	var along := angle_difference(raider.Aim, to_enemy.angle()) * swing_side + SWING_ARC / 2
	return to_enemy.length() <= SWING_REACH and along >= 0 and along <= SWING_ARC * swept() \
		and game.PrototypeIsClear(raider.global_position, enemy.global_position)


# ---- the friend, to try out two Raiders alone. Enemies ignore it.

func move_friend(delta: float) -> void:
	var target := {}
	for grid in grids:
		var away: float = friend_at.distance_to(grid.enemy.position) if grid.alive else INF
		if away < (values.reach + 3 if friend_does == 1 else 12) * TILE and game.PrototypeIsClear(friend_at, grid.enemy.position) \
				and (target.is_empty() or away < friend_at.distance_to(target.enemy.position)):
			target = grid
	if friend_at.distance_to(raider.position) > 12 * TILE:
		friend_at = raider.position
	var wanted: Vector2 = raider.position + Vector2.from_angle(raider.Aim + 2.0) * 2 * TILE
	if game.PrototypeIsClear(raider.position, wanted) and friend_at.distance_to(wanted) > TILE:
		friend_at = friend_at.move_toward(wanted, delta * TILE * (3.7 if friend_does == 1 else 7))
	var aim: float = raider.Aim if target.is_empty() else friend_at.angle_to_point(target.enemy.position)
	friend_aim = rotate_toward(friend_aim, aim, delta * 4)
	friend_beam.position = friend_at
	friend_beam.rotation = friend_aim
	switch(friend_beam, friend_does == 1 and not target.is_empty())
	friend_wait -= delta
	if friend_does == 2 and friend_wait <= 0 and not target.is_empty() and has_open_cell(target):
		friend_wait = 0.8
		bolt = [friend_at, target.enemy.position, clock]
		hit(target, raider, 2)


# ---- drawing

func draw_over() -> void:
	for grid in grids:
		if grid.alive and grid.white > 0 and grid.shown > 0:
			draw_grip(grid)
		if grid.alive and grid.burst > 0:
			var out: float = 1 - grid.burst / 0.4
			var middle: Vector2 = grid.enemy.get_node("Figure").global_position
			over.draw_arc(middle, 14 + 50 * out, 0, TAU, 40, Color(1, 1, 1, 1 - out), 4)
			for ray in 10:
				var way := Vector2.from_angle(ray * TAU / 10 + 0.3)
				over.draw_line(middle + way * (12 + 36 * out), middle + way * (22 + 46 * out), Color(1, 0.8, 0.5, 1 - out), 3)
	if swing_left > 0:
		draw_swing()
	if friend_does > 0:
		over.draw_circle(friend_at, 9, FRIEND)
		over.draw_line(friend_at, friend_at + Vector2.from_angle(friend_aim) * 14, FRIEND, 3)
	if bolt.size() > 0 and clock - bolt[2] < 0.12:
		over.draw_line(bolt[0], bolt[1], VIOLET.lightened(0.4), 2)


# In whole art pixels, so that it fits the style.
func draw_swing() -> void:
	var share := swept()
	for step in range(0, 48):
		var at := step / 47.0
		if at > share:
			break
		var direction := Vector2.from_angle(raider.Aim + (at - 0.5) * SWING_ARC * swing_side)
		var fade := clampf(1 - (share - at) * 1.4, 0, 1)
		for out in range(16, int(SWING_REACH) - 2, 2):
			var edge := out / SWING_REACH
			var spot: Vector2 = (raider.get_node("Figure").global_position + direction * out).snapped(Vector2.ONE * 2)
			over.draw_rect(Rect2(spot, Vector2.ONE * 2), Color(VIOLET.lightened(0.5 * edge), fade * edge * edge))


func draw_overlay() -> void:
	var view := game.get_viewport()
	var zoom := overlay.scale.x
	for grid in grids:
		if not grid.alive or grid.shown <= 0:
			continue
		var cell: float = [5, 4, 3][grid.blocks - 1]
		var body: Vector2 = view.get_canvas_transform() * grid.enemy.get_node("Figure").global_position / zoom
		var radius: float = 14 * KINDS[grid.kind][2] + 4
		# Below the Enemy while the Raider is right above it, or the grid would hide them in a close fight.
		var to_raider: Vector2 = raider.position - grid.enemy.position
		var is_in_the_way: bool = to_raider.y < 0 and to_raider.y > -5 * TILE and absf(to_raider.x) < 1.8 * TILE
		grid.side = move_toward(grid.get("side", -1.0), 1.0 if is_in_the_way else -1.0, 0.15)
		draw_grid(grid, body + Vector2(0, grid.side * (radius + 4 + grid.size * cell / 2)), cell)
		if grid.staggered > 0:
			var share: float = grid.staggered / grid.of
			overlay.draw_arc(body, radius, -PI / 2, -PI / 2 + TAU * share, 32, FILLED, 2)
			for star in 3:
				var spot := (body + Vector2.from_angle(clock * 5 + star * TAU / 3) * Vector2(radius - 4, 5) - Vector2(0, 6)).round()
				overlay.draw_rect(Rect2(spot - Vector2(2, 0), Vector2(5, 1)), Color.WHITE)
				overlay.draw_rect(Rect2(spot - Vector2(0, 2), Vector2(1, 5)), Color.WHITE)
		elif version == 3 and grid.strain > 0:
			overlay.draw_arc(body, radius + 1, 0, TAU, 32, Color(0, 0, 0, 0.5), 3)
			overlay.draw_arc(body, radius + 1, -PI / 2, -PI / 2 + TAU * grid.strain, 32, Color.WHITE, 3)
		if grid.word_left > 0 and grid.word != "":
			overlay.draw_string(ThemeDB.fallback_font, body + Vector2(radius + 3, 3), grid.word, HORIZONTAL_ALIGNMENT_LEFT, -1, 12,
				Color(FILLED if grid.word == "Staggered" else Color.WHITE, minf(1, grid.word_left * 3)))


func draw_grid(grid: Dictionary, middle: Vector2, cell: float) -> void:
	var size: int = grid.size
	var alpha: float = grid.shown
	var corner := (middle - Vector2.ONE * size * cell / 2).round()
	var gap := 1.0 if cell >= 4 else 0.0
	var whole := Rect2(corner - Vector2.ONE, Vector2.ONE * (size * cell + 2 - gap))
	overlay.draw_rect(whole, Color(PLATE, PLATE.a * alpha))
	if grid.held:
		overlay.draw_rect(whole.grow(1), Color(1, 0.9, 0.7, alpha), false, 1)
	var open := {}
	for pattern in grid.patterns:
		for spot in pattern.cells:
			open[spot] = true
	var flicker := int(clock * 7)
	for spot in grid.starts:
		var colour := Color.TRANSPARENT
		if grid.done.has(spot):
			colour = FILLED
		elif is_settled(grid, spot):
			colour = REVEALED if open.has(spot) else Color.TRANSPARENT
		elif grid.reveal > grid.starts[spot]:
			colour = NOISE if hash(Vector3i(spot.x, spot.y, flicker)) % 5 < 3 else HIDDEN
		else:
			colour = HIDDEN
		if grid.flash.has(spot):
			colour = FILLED.lerp(Color.WHITE, clampf(grid.flash[spot] * 2, 0, 1))
		if colour.a > 0:
			overlay.draw_rect(Rect2(corner + Vector2(spot) * cell, Vector2.ONE * (cell - gap)), Color(colour, alpha))
	for seam in range(1, grid.blocks):
		var along := seam * BLOCK * cell - gap
		overlay.draw_rect(Rect2(corner + Vector2(along, 0), Vector2(1, size * cell - gap)), Color(SEAM, alpha))
		overlay.draw_rect(Rect2(corner + Vector2(0, along), Vector2(size * cell - gap, 1)), Color(SEAM, alpha))


# ---- keys

func _input(event: InputEvent) -> void:
	if not is_instance_valid(raider):
		return
	if event is InputEventMouseButton and event.pressed and event.button_index in [MOUSE_BUTTON_WHEEL_UP, MOUSE_BUTTON_WHEEL_DOWN]:
		sword = not sword
	if event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_1, KEY_2, KEY_3, KEY_4, KEY_5: load_version(event.physical_keycode - KEY_1)
			KEY_UP: chosen = posmod(chosen - 1, knobs().size())
			KEY_DOWN: chosen = (chosen + 1) % knobs().size()
			KEY_LEFT: turn(-1)
			KEY_RIGHT: turn(1)
			KEY_TAB: sword = not sword
			KEY_C:
				cast = (cast + 1) % CASTS.size()
				renew()
			KEY_X: renew()
			KEY_B: friend_does = (friend_does + 1) % 3
			KEY_Q: lantern = not lantern
			KEY_L:
				room_light = not room_light
				apply_room()
			KEY_H: help = not help


func knobs() -> Array:
	return KNOBS.filter(func(knob): return version in knob[4])


func turn(by: int) -> void:
	var knob: Array = knobs()[chosen]
	values[knob[0]] = knob[2][clampi(knob[2].find(values[knob[0]]) + by, 0, knob[2].size() - 1)]
	apply_room()


func describe() -> String:
	var lines := ["1 to 5: change the version", "Arrow keys: choose and change", ""]
	for index in knobs().size():
		var knob: Array = knobs()[index]
		var value = values[knob[0]]
		var reads: String = knob[3][knob[2].find(value)] if knob[3] is Array else str(value).trim_suffix(".0") + knob[3]
		lines.append("%s %s: %s" % [">" if index == chosen else "   ", knob[1], reads])
	lines.append_array(["", "Hold Shift: focus the beam", "Left click: %s (Tab)" % ("sword" if sword else "Shots"),
		"Q: lamp %s     L: room light %s" % ["on" if lantern else "off", "on" if room_light else "off"],
		"C: Enemies (%s)" % " + ".join(CASTS[cast]), "X: start over",
		"B: friend (%s)" % ["none", "uses the beam", "attacks"][friend_does], "H: hide this", "",
		"Strikes taken: %d of 3" % (raider.PrototypeStrikes - fight.strikes)])
	if not results.is_empty():
		lines.append("Last fight: %s" % results[0].get_slice(": ", 1))
	return "\n".join(lines)


# ---- playing by itself

var bot_focuses := false
var bot_until := 0.0
var bot_rests := 0.0
var bot_plan := 0

func play_by_itself() -> void:
	if waiting > 0 or clock > bot_until:
		if clock > bot_until:
			if bot_until > 0:
				print("TIMEOUT ", VERSIONS[version][0], " ", CASTS[cast], " after %.0f s, " % fight.seconds, fight, ", Strikes ", raider.PrototypeStrikes - fight.strikes)
				for grid in grids:
					print("   Raider ", raider.position / TILE, " aims ", raider.Aim, ", Enemy ", grid.enemy.position / TILE, " ", grid.enemy.State,
						", reveal ", grid.reveal, ", focuses ", bot_focuses, ", clear ", game.PrototypeIsClear(raider.position, grid.enemy.position))
			next_plan()
		elif waiting < 0.1:
			next_plan()
		return
	var alive := grids.filter(func(grid): return grid.alive)
	alive.sort_custom(func(a, b): return a.enemy.position.distance_to(raider.position) < b.enemy.position.distance_to(raider.position))
	var target: Dictionary = alive[0]
	var enemy: Node2D = target.enemy
	var away: float = enemy.position.distance_to(raider.position) / TILE
	var clear: bool = game.PrototypeIsClear(raider.position, enemy.position)
	raider.PrototypeAim = raider.position.angle_to_point(enemy.position)
	# In the grip of the beam it is no danger, but once it is free the sword has to stop it.
	var comes: bool = target.time > 0.5 and (enemy.State == "lunging" or enemy.State == "winding up" and away < 3)
	if version == 4 and target.strain > 0.8 and bot_plan % 2 == 0:
		bot_rests = 0.8
	bot_rests -= 1 / 60.0
	# Every other fight it holds until the Enemy breaks free.
	var holds_on: bool = version == 4 and bot_plan % 2 == 1 and fight.freed == 0
	bot_focuses = bot_rests <= 0 and clear and (target.reveal < 0.95 or holds_on) and not comes and away > 2.2 and away < values.reach
	press("fire", not bot_focuses and (away < 2.3 or enemy.State == "lunging"))
	var walk := Vector2.ZERO
	if away > (values.reach - 1.5 if target.reveal < 0.95 else 1.4):
		walk = raider.position.direction_to(enemy.position)
	if not clear:
		# Round whatever is in the way, now on one side and now on the other.
		walk = raider.position.direction_to(enemy.position).rotated(1.3 if int(clock / 2) % 2 == 0 else -1.3)
	press("move_right", walk.x > 0.3)
	press("move_left", walk.x < -0.3)
	press("move_down", walk.y > 0.3)
	press("move_up", walk.y < -0.3)


func press(action: String, on: bool) -> void:
	if on:
		Input.action_press(action)
	else:
		Input.action_release(action)


func next_plan() -> void:
	# One version, whose number the environment variable gives, against some casts, three times each.
	var casts := [1, 2, 4]
	var rounds := 3
	if bot_plan >= casts.size() * rounds:
		get_tree().quit()
		return
	cast = casts[bot_plan / rounds]
	load_version(OS.get_environment("PROTOTYPE_AUTOPLAY").to_int() - 1)
	friend_does = 0
	raider.position = Vector2(640, 384)
	bot_until = clock + 90
	bot_plan += 1


# Saves a picture of each moment that has to be readable into the folder that the environment variable names.
var taken := {}

func take_pictures() -> void:
	var now := ""
	if clock > 20:
		get_tree().quit()
	for grid in grids:
		if grid.shown > 0.8 and grid.staggered > 0 and grid.staggered < grid.of - 0.3:
			now = "staggered"
		elif grid.burst > 0 and grid.burst < 0.28:
			now = "burst"
		elif grid.shown > 0.8 and grid.held and grid.strain > 0.6:
			now = "strain"
	if now != "" and not taken.has(now):
		taken[now] = true
		await RenderingServer.frame_post_draw
		get_viewport().get_texture().get_image().save_png("%s/%d_%s.png" % [OS.get_environment("PROTOTYPE_PICTURES"), version + 1, now])
		if taken.size() == (2 if version > 2 else 1):
			get_tree().quit()
