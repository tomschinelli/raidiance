extends Node
# PROTOTYPE, throwaway. Never merge this.
# Question: do the rules on Sections, Modes and Effective attacks feel right in a real fight? (issue #156)
# Verdict by Tom: only an attack whose full shape fits is a Critical Strike (called Effective here), it spreads to the cells around, and the shape shows only then.
#   prototype\play.cmd   builds it and starts it
# Right click changes the Mode, Tab the Weapon, C the Enemies, and the arrow keys change single values. All keys are on the screen.
# The Lantern and its beam are as Tom chose them in prototype/staggering (#163).
# Rough stand-ins, because other tickets decide them: the Weapons (#166), regeneration (#157).

const TILE := 32.0
const BLOCK := 7

# Sections per side, the Patterns in each Section, and the size of the body. No Weapon reaches the middle Section of the Boss.
const KINDS := {
	"Weak": [1, [[0]], 1.0],
	"Strong": [1, [[1, 2]], 1.15],
	"Elite": [2, [[0], [3], [4], [1]], 1.35],
	"Champion": [2, [[0, 3], [4, 1], [2, 5], [3, 1]], 1.45],
	"Boss": [3, [[0], [3], [1], [4], [], [2], [5], [1], [0]], 1.8],
}
const CASTS := [["Weak"], ["Strong"], ["Weak", "Weak", "Strong"], ["Strong", "Strong", "Strong"], ["Elite"], ["Elite", "Weak", "Weak"], ["Champion"], ["Boss"]]
const SPOTS := [Vector2(850, 600), Vector2(460, 640), Vector2(850, 250)]

# Reach in tiles, the arc of the swing in degrees (0 fires a bolt), and the seconds between attacks.
const WEAPONS := [
	{"name": "Sword", "every": 0.5, "reach": 2.0, "arc": 130.0, "pitch": 1.0},
	{"name": "Staff", "every": 0.8, "reach": 12.0, "arc": 0.0, "pitch": 1.5},
	{"name": "Hammer", "every": 1.0, "reach": 2.2, "arc": 100.0, "pitch": 0.6},
]
const FRIEND_DOES := ["none", "beam", "Sword", "Staff", "Hammer"]
const BOLT_SPEED := 16.0
# How much of a push is left on Enemies with 1, 2 and 3 Sections per side.
const PUSHED_BY := [1.0, 0.6, 0.25]
const BURST_SECONDS := 0.3
const BY_HAND := [
	"...#... ..#.#.. .#...#. #..#..# .#...#. ..#.#.. ...#...",
	"#.....# .#...#. ..#.#.. ...#... ...#... ...#... ...#...",
	"..###.. .#...#. #.#.#.# #.....# .#####. ..#.#.. .......",
	".#####. #...... #...... .####.. .....#. .....#. #####..",
	"#..#..# #..#..# #..#..# .#####. ...#... ...#... ...#...",
	"....##. ...##.. ..##... .#####. ...##.. ..##... .##....",
]

# For each number of Modes: the Mode of the Sword, the Staff and the Hammer that make up each of the six Patterns.
# They leave as many cells empty as possible, so that a wrong Mode does not fit. With 2 Modes hardly any are left.
const OF_EACH := {
	2: [[1, 0, 0], [0, 0, 1], [1, 0, 1], [0, 0, 0], [1, 0, 0], [0, 0, 1]],
	3: [[0, 0, 1], [1, 1, 1], [2, 0, 1], [0, 0, 2], [1, 0, 0], [0, 1, 1]],
	4: [[0, 0, 2], [2, 1, 1], [1, 0, 0], [0, 2, 0], [2, 0, 3], [0, 3, 2]],
}

# The spread shows a moment after the hit, so that one sees it run outwards.
const SPREAD_SECONDS := 0.45
const SPREAD_WAITS := 0.1
const SPREAD_REACH := 4.0
const SPREAD_COLOUR := Color(0.95, 0.35, 0.85)

const CUE_SECONDS := 0.55
# So much of the Ward must be back before the cue can come again.
const WARD_IS_BACK := 0.6

# Each value one can change: its name, what it can be, and its unit. WEAPON is the one in hand.
const KNOBS := [
	["modes", "Modes per Weapon", [2, 3, 4], ""],
	["effective", "Effective is", [0, 1, 2, 3], ["half of the shape", "a third of the shape", "the best of its Modes", "the full shape"]],
	["spread", "Effective hits spread to", [0, 1, 2, 3], ["nothing", "the cells around", "the Sections next to it", "Enemies nearby"]],
	["stagger", "WEAPON Staggers for", [0.0, 0.15, 0.25, 0.4, 0.6], " s"],
	["push", "WEAPON pushes by", [0.0, 0.3, 0.6, 1.0, 1.5, 2.5], " tiles"],
	["again", "No new Stagger for", [0.0, 0.5, 1.0, 2.0], " s after one"],
	["slower", "Wait after a not Effective one", [1.0, 1.5, 2.0], " times as long"],
	["close", "Unfinished Patterns close after", [0, 25, 15, 10, 6], ["never", "25 s", "15 s", "10 s", "6 s"]],
	["alone", "Left alone, it regenerates after", [8, 15, 25, 40, 0], ["8 s", "15 s", "25 s", "40 s", "never"]],
	["pace", "Regenerates", [0, 1, 2], ["as fast as before", "slower", "much slower"]],
	["border", "Outline stays past the border for", [0, 8, 15, 25], " degrees"],
	["finished", "On the side of a finished Section", [0, 1], ["nothing to hit", "hit the next open one"]],
	["source", "Patterns are", [0, 1, 2], ["drawn by hand", "Weapon shapes", "a shape of each Weapon"]],
	["shows", "Show my shape", [0, 1], ["always", "only if Effective"]],
	["tells", "Outline turns gold if Effective", [0, 1], ["no", "yes"]],
	["lit", "Enemy speed in normal Light", [100, 70, 50, 30, 20], "%"],
	["revealed", "Everything is revealed at once", [0, 1], ["no", "yes"]],
]
const TREMBLES_BY := 1.5
const TREMBLES_WHEN_REVEALED := 0.75

# The white pulse on an Enemy in the beam: how see-through at its weakest and strongest, and how long one takes.
const PULSE_FROM := 0.05
const PULSE_TO := 0.2
const PULSE_SECONDS := 1.5

const PLATE := Color(0.06, 0.04, 0.09, 0.8)
const HIDDEN := Color(0.2, 0.15, 0.28)
const NOISE := Color(0.62, 0.55, 0.75)
const REVEALED := Color(0.86, 0.95, 1.0)
const FILLED := Color(1.0, 0.72, 0.15)
const SEAM := Color(0.28, 0.22, 0.38)
const VIOLET := Color(0.72, 0.35, 1.0)
const FRIEND := Color(0.35, 0.75, 1.0)

const REVEAL_SECONDS := 14.0
const FOCUSED_REVEAL_SECONDS := 2.5
# For each value of "Regenerates": seconds per cell of an unfinished Pattern, seconds per filled cell once it is left alone, and seconds for the whole Ward.
const REGENERATES := [[0.15, 0.4, 14.0], [0.4, 0.9, 30.0], [0.8, 1.5, 60.0]]

# Warm like fire, and the beam a little lighter.
const LAMP_COLOUR := Color(1.0, 0.68, 0.38)
const BEAM_COLOUR := Color(1.0, 0.75, 0.47)
# In degrees to either side, for each value of "The beam shakes".
const SWAY := [0.0, 2.0, 5.0, 9.0]
const JITTER := [0.0, 0.7, 1.5, 2.5]

const SWING_SECONDS := 0.2

var values := {"slow": 10, "boss": 50, "linger": 1.0, "reach": 9.0, "width": 80.0, "shake": 2, "lamp_reach": 18.0, "lamp_width": 110.0, "core": 1,
	"modes": 4, "effective": 3, "spread": 1, "again": 0.0, "slower": 1.0, "close": 15, "alone": 25, "pace": 2, "border": 8, "finished": 0, "source": 2, "shows": 1, "tells": 0, "lit": 50, "revealed": 0}
# For each Weapon.
var stagger_of := [0.25, 0.15, 0.4]
var push_of := [0.3, 0.3, 1.5]
var mode_in := [0, 0, 0]
var weapon := 0
var mode_cache := {}
var bolts: Array[Dictionary] = []
# From one Enemy to another, for as long as they show.
var links: Array[Dictionary] = []
var shake := 0.0
var bar: Control
var big_sound: AudioStreamPlayer2D
var dull_sound: AudioStreamPlayer2D
var swing_weapon := 0
var swing_mode := 0
var chosen := 0
var cast := 1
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
var cue_sound: AudioStreamPlayer2D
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

var fight := {}
var results: Array[String] = []

# Plays by itself without a window, to check that it works:   PROTOTYPE_AUTOPLAY=1 godot --headless --fixed-fps 60 --path . -- --host
var autoplay := OS.has_environment("PROTOTYPE_AUTOPLAY")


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
	raider.PrototypeFiresShots = false
	for light in [wide, focused]:
		light.rotation = raider.Aim
	focused.rotation += beam_shake()
	for grid in grids:
		if grid.alive:
			grid.block = pick(grid, raider.position, grid.block)
			grid.friend_block = pick(grid, friend_at, grid.friend_block)
	move_friend(delta)
	swing(delta, focus)
	move_bolts(delta)
	for grid in grids:
		live(grid, delta)
	for link in links.duplicate():
		link.left -= delta
		if link.left <= 0:
			links.erase(link)
	if waiting > 0:
		waiting -= delta
		if waiting <= 0:
			renew()
	count_fight(delta)


func _process(delta: float) -> void:
	if not is_instance_valid(raider) or not is_instance_valid(over):
		return
	for grid in grids:
		vibrate(grid)
	overlay.scale = game.get_viewport().get_canvas_transform().get_scale()
	over.queue_redraw()
	overlay.queue_redraw()
	bar.queue_redraw()
	shake = maxf(0, shake - delta * 25)
	var camera := game.get_viewport().get_camera_2d()
	if camera != null:
		camera.offset = Vector2.from_angle(randf() * TAU) * shake
	text.visible = help
	text.text = describe()
	if OS.has_environment("PROTOTYPE_PICTURES"):
		take_pictures()


# How far the beam is off from where the Raider aims: a slow, irregular sway and a fast jitter.
func beam_shake() -> float:
	var sway := 0.6 * sin(clock * 3.1) + 0.4 * sin(clock * 7.3 + 1.3)
	return deg_to_rad(sway * SWAY[values.shake] + randf_range(-1, 1) * JITTER[values.shake])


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
	text.position = Vector2(10, 40)
	text.add_theme_constant_override("line_spacing", 0)
	bar = Control.new()
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(bar)
	bar.draw.connect(draw_bar)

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
	cue_sound = make_player(room, 0.6, "cue", -9)
	big_sound = make_player(room, 0.35, "big", 0)
	dull_sound = make_player(room, 0.12, "dull", -8)
	for sound in [swoosh, hum]:
		game.add_child(sound)
	apply_room()
	renew()


func make_player(room: Node, seconds: float, kind: String, loudness: float) -> AudioStreamPlayer2D:
	var player := AudioStreamPlayer2D.new()
	player.stream = make_sound(seconds, kind)
	player.volume_db = loudness
	player.max_distance = 20 * TILE
	player.max_polyphony = 3
	room.add_child(player)
	return player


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
		elif kind == "cue":
			# As the sound of an Enemy that tears itself free had it, but duller and without a hard start.
			smooth = lerpf(smooth, randf_range(-1, 1), 0.14)
			value = (smooth * 1.7 + sin(TAU * (300 - 350 * time) * time) * 0.55) * pow(1 - share, 1.7) * minf(1, time / 0.03)
		elif kind == "big":
			# A deep thump with a bright crack on top.
			smooth = lerpf(smooth, randf_range(-1, 1), 0.6)
			value = sin(TAU * (130 - 160 * time) * time) * pow(1 - share, 1.5) * 1.1 + smooth * pow(1 - share, 6) * 1.2 \
				+ sin(TAU * 880 * time) * pow(1 - share, 3) * 0.25
		elif kind == "dull":
			smooth = lerpf(smooth, randf_range(-1, 1), 0.08)
			value = smooth * pow(1 - share, 2) * 2.5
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
	bolts.clear()
	links.clear()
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
	fight = {"seconds": 0.0, "attacks": 0, "hits": 0, "effective": 0, "friend_hits": 0, "strikes": raider.PrototypeStrikes, "begun": false,
		"stopped": 0.0, "lived": 0.0, "used": {}}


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
		"tremble": 0.0, "white": 0.0, "slow_left": 0.0, "revealed": false, "cue": 0.0, "word": "", "word_left": 0.0,
		"block": 0, "friend_block": 0, "spread": {}, "burst": 0.0, "stopped": 0.0, "immune": 0.0}
	grid.size = grid.blocks * BLOCK
	# The same for every Enemy of this kind, so that one can learn them.
	for block in KINDS[kind][1].size():
		for which in KINDS[kind][1][block]:
			var cells: Array = pattern_shape(which).map(func(cell): return cell + corner_of(grid, block))
			grid.patterns.append({"cells": cells, "block": block, "complete": false, "idle": 0.0})
	for y in grid.size:
		for x in grid.size:
			grid.starts[Vector2i(x, y)] = randf_range(0, 0.45)
			grid.settles[Vector2i(x, y)] = randf_range(0.5, 0.98)
	grid.full_at = grid.settles.values().max()
	grids.append(grid)


# ---- Weapons, their Modes and the Patterns

func cells_where(rule: Callable) -> Array:
	var cells := []
	for y in BLOCK:
		for x in BLOCK:
			if rule.call(x, y):
				cells.append(Vector2i(x, y))
	return cells


# All shapes that the Weapon can attack with. Together they always cover a whole Section.
func modes_of(which: int) -> Array:
	var key := Vector2i(which, values.modes)
	if not mode_cache.has(key):
		mode_cache[key] = make_modes(which, values.modes)
	return mode_cache[key]


func make_modes(which: int, count: int) -> Array:
	var ring := func(x, y): return maxi(absi(x - 3), absi(y - 3))
	match which:
		0:
			var slash := func(x, y): return absi(x - y) <= 1
			var back := func(x, y): return absi(x + y - 6) <= 1
			var down := func(x, _y): return x >= 2 and x <= 4
			var across := func(_x, y): return y >= 2 and y <= 4
			match count:
				2: return [cells_where(func(x, y): return slash.call(x, y) or back.call(x, y)), cells_where(func(x, y): return down.call(x, y) or across.call(x, y))]
				3: return [cells_where(slash), cells_where(back), cells_where(func(x, y): return down.call(x, y) or across.call(x, y))]
			return [cells_where(slash), cells_where(down), cells_where(back), cells_where(across)]
		1:
			var core := cells_where(func(x, y): return ring.call(x, y) <= 1)
			var middle := cells_where(func(x, y): return ring.call(x, y) == 2)
			match count:
				2: return [cells_where(func(x, y): return ring.call(x, y) <= 2), cells_where(func(x, y): return ring.call(x, y) == 3)]
				3: return [core, middle, cells_where(func(x, y): return ring.call(x, y) == 3)]
			return [core, middle, cells_where(func(_x, y): return y == 0 or y == 6), cells_where(func(x, _y): return x == 0 or x == 6)]
	match count:
		2: return [cells_where(func(x, _y): return x <= 3), cells_where(func(x, _y): return x >= 3)]
		3: return [cells_where(func(x, _y): return x <= 2), cells_where(func(x, _y): return x >= 2 and x <= 4), cells_where(func(x, _y): return x >= 4)]
	return [cells_where(func(x, y): return x <= 3 and y <= 3), cells_where(func(x, y): return x >= 3 and y <= 3),
		cells_where(func(x, y): return x >= 3 and y >= 3), cells_where(func(x, y): return x <= 3 and y >= 3)]


# Six Patterns: drawn by hand, each the shape of one Weapon's Mode, or each made of one Mode of every Weapon.
func pattern_shape(which: int) -> Array:
	if values.source == 1:
		var from: Array = [[0, 0], [1, 1], [0, 3], [2, 1], [0, 2], [2, 3]][which]
		return modes_of(from[0])[mini(from[1], values.modes - 1)]
	if values.source == 2:
		var parts: Array = OF_EACH[values.modes][which]
		return cells_where(func(x, y): return range(3).any(func(tool): return Vector2i(x, y) in modes_of(tool)[parts[tool]]))
	var rows: PackedStringArray = BY_HAND[which].split(" ")
	return cells_where(func(x, y): return rows[y][x] == "#")


func corner_of(grid: Dictionary, block: int) -> Vector2i:
	return Vector2i(block % grid.blocks, block / grid.blocks) * BLOCK


# The Section on the side of the Enemy where they stand. The middle one of a Boss is on no side.
func pick(grid: Dictionary, from: Vector2, old: int) -> int:
	if grid.blocks == 1:
		return 0
	var angle: float = grid.enemy.global_position.angle_to_point(from)
	var best := old
	var least := INF
	for block in grid.blocks * grid.blocks:
		var side: Vector2 = Vector2(block % grid.blocks, block / grid.blocks) - Vector2.ONE * (grid.blocks - 1) / 2.0
		if side == Vector2.ZERO or values.finished == 1 and not is_unfinished(grid, block):
			continue
		# The old one stays until they are clearly on the side of another.
		var off := absf(angle_difference(angle, side.angle())) - (deg_to_rad(2 * values.border) if block == old else 0.0)
		if off < least:
			least = off
			best = block
	return best


func is_unfinished(grid: Dictionary, block: int) -> bool:
	return grid.patterns.any(func(pattern): return pattern.block == block and not pattern.complete)


# What an attack with this Mode would do to this Section now.
func judge(grid: Dictionary, block: int, which: int, mode: int) -> Dictionary:
	var corner := corner_of(grid, block)
	var covers := {}
	for cell in modes_of(which)[mode]:
		covers[cell + corner] = true
	var fills := open_cells(grid, block, covers)
	var completes: bool = grid.patterns.any(func(pattern):
		return pattern.block == block and not pattern.complete and pattern.cells.all(func(cell): return grid.done.has(cell) or fills.has(cell)))
	return {"covers": covers, "fills": fills.keys(), "completes": completes}


# Those of the cells that an attack can fill: revealed and still open ones of a Pattern.
func open_cells(grid: Dictionary, block: int, covers: Dictionary) -> Dictionary:
	var open := {}
	for pattern in grid.patterns:
		if pattern.block == block and not pattern.complete:
			for cell in pattern.cells:
				if covers.has(cell) and not grid.done.has(cell) and is_settled(grid, cell):
					open[cell] = true
	return open


func is_effective(grid: Dictionary, block: int, which: int, mode: int, result: Dictionary) -> bool:
	var filled: int = result.fills.size()
	if filled == 0:
		return false
	if values.effective == 3:
		return is_all_on_patterns(grid, block, result.covers)
	if result.completes:
		return true
	match values.effective:
		0: return filled * 2 >= result.covers.size()
		1: return filled * 3 >= result.covers.size()
	for other in modes_of(which).size():
		if judge(grid, block, which, other).fills.size() > filled:
			return false
	return true


# Whether every cell is one of a Pattern and revealed. Filled ones count too, because Patterns overlap.
func is_all_on_patterns(grid: Dictionary, block: int, covers: Dictionary) -> bool:
	return covers.keys().all(func(cell):
		return (grid.done.has(cell) or is_settled(grid, cell)) and grid.patterns.any(func(pattern): return pattern.block == block and cell in pattern.cells))


func best_mode(grid: Dictionary, block: int, which: int) -> int:
	var best := 0
	var most := -1
	for mode in modes_of(which).size():
		var result := judge(grid, block, which, mode)
		var filled: int = result.fills.size()
		if values.effective == 3 and is_effective(grid, block, which, mode, result):
			filled += 100
		if filled > most:
			most = filled
			best = mode
	return best


func mode_now() -> int:
	return mini(mode_in[weapon], modes_of(weapon).size() - 1)


func turn_mode(by: int) -> void:
	mode_in[weapon] = posmod(mode_now() + by, modes_of(weapon).size())


func is_settled(grid: Dictionary, cell: Vector2i) -> bool:
	return grid.reveal >= grid.settles[cell]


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
	grip(grid, delta)
	grid.word_left -= delta
	grid.burst = maxf(0, grid.burst - delta)
	grid.stopped = maxf(0, grid.stopped - delta)
	grid.immune = maxf(0, grid.immune - delta)
	# While it is seen, Light still Weakens it, so it is not left alone.
	grid.alone = 0.0 if grid.held or seen else grid.alone + delta
	if values.revealed == 1:
		grid.reveal = 1.0
	elif grid.held:
		grid.reveal = minf(1, grid.reveal + beams * delta / FOCUSED_REVEAL_SECONDS)
	elif seen:
		grid.reveal = minf(1, grid.reveal + delta / REVEAL_SECONDS)
	elif values.alone > 0 and grid.alone > values.alone:
		if grid.done.is_empty():
			grid.reveal = maxf(0, grid.reveal - delta / REGENERATES[values.pace][2])
		else:
			grid.alone -= REGENERATES[values.pace][1]
			grid.done.erase(grid.done.keys().back())
			for pattern in grid.patterns:
				pattern.complete = pattern.cells.all(func(cell): return grid.done.has(cell))
	close_unfinished(grid, delta)
	watch_reveal(grid)
	for cell in grid.flash.keys():
		grid.flash[cell] -= delta
		if grid.flash[cell] <= 0:
			grid.flash.erase(cell)
	for cell in grid.spread.keys():
		grid.spread[cell] -= delta
		if grid.spread[cell] <= 0:
			grid.spread.erase(cell)


# On strong Enemies, a Pattern that nobody goes on with closes again, one cell after the other.
func close_unfinished(grid: Dictionary, delta: float) -> void:
	if grid.kind == "Weak" or values.close == 0:
		return
	for pattern in grid.patterns:
		pattern.idle += delta
		if pattern.complete or pattern.idle < values.close:
			continue
		for cell in pattern.cells:
			var is_held: bool = grid.patterns.any(func(other): return other != pattern and cell in other.cells and (other.complete or other.idle < values.close))
			if grid.done.has(cell) and not is_held:
				grid.done.erase(cell)
				pattern.idle -= REGENERATES[values.pace][0]
				break


# ---- what the beam does, and the cue once it is done: this is what the prototype is about

func grip(grid: Dictionary, delta: float) -> void:
	# The slow motion lasts a little longer than the beam, while the trembling and the pulse fade out.
	grid.slow_left = values.linger if grid.held else maxf(0, grid.slow_left - delta)
	var is_slow: bool = grid.held or grid.slow_left > 0
	var fades: float = 1.0 if grid.held else grid.slow_left / maxf(0.01, values.linger)
	grid.enemy.PrototypeTime = (values.boss if grid.kind == "Boss" else values.slow) / 100.0 if is_slow else 1.0
	# Normal Light slows it too, but only while it stands in it. The slower of the two counts.
	if game.PrototypeIsInLight(grid.enemy.global_position):
		grid.enemy.PrototypeTime = minf(grid.enemy.PrototypeTime, values.lit / 100.0)
	grid.white = move_toward(grid.white, 1.0, delta * 5) if grid.held else minf(grid.white, fades)
	# It also calms down once the light has done its work, but stays slow.
	grid.tremble = (TREMBLES_WHEN_REVEALED if grid.revealed else TREMBLES_BY) * fades if is_slow else 0.0
	grid.cue = maxf(0, grid.cue - delta)


# The cue comes once when the last cell is revealed, and again only after much of the Ward came back.
func watch_reveal(grid: Dictionary) -> void:
	if grid.revealed:
		grid.revealed = grid.reveal >= WARD_IS_BACK
	elif grid.reveal >= grid.full_at:
		grid.revealed = true
		play_cue(grid)


func play_cue(grid: Dictionary) -> void:
	grid.cue = CUE_SECONDS
	cue_sound.position = grid.enemy.position
	cue_sound.play()


# ---- what an attack does: this is what the prototype is about

func hit(grid: Dictionary, which: int, mode: int, from: Vector2, mine: bool) -> void:
	if not grid.alive:
		return
	var block: int = grid.block if mine else grid.friend_block
	var result := judge(grid, block, which, mode)
	var effective := is_effective(grid, block, which, mode, result)
	fight["hits" if mine else "friend_hits"] += 1
	if mine:
		fight.effective += 1 if effective else 0
	grid.alone = 0.0
	fill(grid, block, result.fills, false)
	if effective:
		impact(grid, which, from)
		spread(grid, block, result.covers, which, mode, mine)
	else:
		grid.enemy.PrototypeShrugOff(raider)
		play_at(dull_sound, grid.enemy.position)
		if mine:
			swing_wait += WEAPONS[which].every * (values.slower - 1.0)
			if result.fills.is_empty():
				say(grid, "nothing to fill" if not is_unfinished(grid, block) else "hidden by the Ward" if grid.reveal < grid.full_at else "does not fit")
	die_if_filled(grid)


func fill(grid: Dictionary, block: int, cells: Array, is_spread: bool) -> void:
	for cell in cells:
		grid.done[cell] = true
		if is_spread:
			grid.spread[cell] = SPREAD_SECONDS
		else:
			grid.flash[cell] = 0.3
	for pattern in grid.patterns:
		if pattern.complete or pattern.block != block:
			continue
		if cells.any(func(cell): return cell in pattern.cells):
			pattern.idle = 0.0
		if pattern.cells.all(func(cell): return grid.done.has(cell)):
			pattern.complete = true
			for cell in pattern.cells:
				grid.flash[cell] = 0.5


func die_if_filled(grid: Dictionary) -> void:
	if grid.alive and grid.patterns.all(func(pattern): return pattern.complete):
		die(grid)


# An Effective hit also fills cells near by. That is no hit of its own: it has no impact and never spreads on.
func spread(grid: Dictionary, block: int, covers: Dictionary, which: int, mode: int, mine: bool) -> void:
	match values.spread:
		1:
			var around := {}
			for cell in covers:
				for x in [-1, 0, 1]:
					for y in [-1, 0, 1]:
						around[cell + Vector2i(x, y)] = true
			fill(grid, block, open_cells(grid, block, around).keys(), true)
		2:
			var at := Vector2i(block % grid.blocks, block / grid.blocks)
			for side in [Vector2i.UP, Vector2i.DOWN, Vector2i.LEFT, Vector2i.RIGHT]:
				var next: Vector2i = at + side
				# Nothing but a Light Puzzle reaches the middle Section of a Boss.
				var is_middle: bool = grid.blocks == 3 and next == Vector2i.ONE
				if next.x >= 0 and next.y >= 0 and next.x < grid.blocks and next.y < grid.blocks and not is_middle:
					var beside: int = next.y * grid.blocks + next.x
					fill(grid, beside, judge(grid, beside, which, mode).fills, true)
		3:
			for other in grids:
				if other == grid or not other.alive or other.enemy.position.distance_to(grid.enemy.position) > SPREAD_REACH * TILE \
						or not game.PrototypeIsClear(grid.enemy.position, other.enemy.position):
					continue
				var facing: int = other.block if mine else other.friend_block
				var fills: Array = judge(other, facing, which, mode).fills
				if fills.is_empty():
					continue
				other.alone = 0.0
				fill(other, facing, fills, true)
				links.append({"from": grid.enemy.position, "to": other.enemy.position, "left": SPREAD_SECONDS})
				die_if_filled(other)


# Staggers it, which breaks off a Strike, and pushes it away. The stronger it is, the less far.
func impact(grid: Dictionary, which: int, from: Vector2) -> void:
	grid.burst = BURST_SECONDS
	shake = maxf(shake, 2.0 + 2.0 * push_of[which])
	play_at(big_sound, grid.enemy.position)
	if grid.immune > 0:
		grid.enemy.PrototypeShrugOff(raider)
		return
	grid.immune = stagger_of[which] + values.again
	grid.stopped = stagger_of[which]
	grid.enemy.PrototypeFlinch(raider, stagger_of[which])
	grid.enemy.PrototypePush(from.direction_to(grid.enemy.position) * push_of[which] * TILE * PUSHED_BY[grid.blocks - 1])


func play_at(sound: AudioStreamPlayer2D, at: Vector2) -> void:
	sound.position = at
	sound.pitch_scale = randf_range(0.93, 1.07)
	sound.play()


func say(grid: Dictionary, word: String) -> void:
	grid.word = word
	grid.word_left = 0.6


func die(grid: Dictionary) -> void:
	grid.alive = false
	grid.enemy.PrototypeDie()
	if grids.all(func(other): return not other.alive):
		var strikes: int = raider.PrototypeStrikes - fight.strikes
		var used := " and ".join(fight.used.keys())
		if friend_does > 0:
			used += " with a friend (%s)" % FRIEND_DOES[friend_does]
		results.push_front("%s, %s: %.0f s, %d hits, %.0f%% Effective, %d Strikes, stopped %.0f%%" % ["+".join(CASTS[cast]), used,
			fight.seconds, fight.hits, 100.0 * fight.effective / maxi(1, fight.hits), strikes, 100 * fight.stopped / maxf(0.1, fight.lived)])
		results.resize(mini(results.size(), 3))
		if autoplay:
			tally.append([fight.seconds, fight.hits, 100.0 * fight.effective / maxi(1, fight.hits), strikes, 100 * fight.stopped / maxf(0.1, fight.lived), fight.friend_hits])
		fight.begun = false
		waiting = 2.5


func count_fight(delta: float) -> void:
	var alive := grids.filter(func(grid): return grid.alive)
	if alive.is_empty():
		return
	fight.begun = fight.begun or alive.any(func(grid): return grid.reveal > 0.1 and grid.shown > 0.5)
	if fight.begun:
		fight.seconds += delta
		for grid in alive:
			fight.lived += delta
			fight.stopped += delta if grid.stopped > 0 else 0.0


# ---- the sword

func swing(delta: float, focus: bool) -> void:
	swing_wait -= delta
	var held := Input.is_action_pressed("fire")
	if held and not focus and swing_wait <= 0 and not raider.IsDowned and not game.IsMenuOpen:
		if autoplay:
			bot_choose()
		var kind: Dictionary = WEAPONS[weapon]
		swing_wait = kind.every
		swing_weapon = weapon
		swing_mode = mode_now()
		fight.attacks += 1
		fight.used[kind.name] = true
		raider.get_node("Figure").ShowFiring()
		swoosh.pitch_scale = randf_range(0.9, 1.15) * kind.pitch
		swoosh.play()
		if kind.arc == 0:
			shoot(raider.position, raider.Aim, weapon, swing_mode, true)
		else:
			swing_left = SWING_SECONDS
			swing_side = -swing_side
			swing_hit = []
	if swing_left <= 0:
		return
	for grid in grids:
		if grid.alive and not grid in swing_hit and is_swept(grid.enemy):
			swing_hit.append(grid)
			hit(grid, swing_weapon, swing_mode, raider.position, true)
	swing_left -= delta


func shoot(from: Vector2, aim: float, which: int, mode: int, mine: bool) -> void:
	bolts.append({"from": from, "at": from, "aim": aim, "left": 12 * TILE, "weapon": which, "mode": mode, "mine": mine})


func move_bolts(delta: float) -> void:
	for bolt in bolts.duplicate():
		var next: Vector2 = bolt.at + Vector2.from_angle(bolt.aim) * BOLT_SPEED * TILE * delta
		bolt.left -= BOLT_SPEED * TILE * delta
		var struck := grids.filter(func(grid):
			return grid.alive and Geometry2D.get_closest_point_to_segment(grid.enemy.position, bolt.at, next).distance_to(grid.enemy.position) < 15 * KINDS[grid.kind][2])
		if not struck.is_empty():
			hit(struck[0], bolt.weapon, bolt.mode, bolt.from, bolt.mine)
		if not struck.is_empty() or bolt.left <= 0 or not game.PrototypeIsClear(bolt.at, next):
			bolts.erase(bolt)
		bolt.at = next


func swept() -> float:
	return clampf(1 - swing_left / SWING_SECONDS + 0.15, 0, 1)


func is_swept(enemy: Node2D) -> bool:
	var kind: Dictionary = WEAPONS[swing_weapon]
	var to_enemy: Vector2 = enemy.global_position - raider.global_position
	var along := angle_difference(raider.Aim, to_enemy.angle()) * swing_side + deg_to_rad(kind.arc) / 2
	return to_enemy.length() <= kind.reach * TILE and along >= 0 and along <= deg_to_rad(kind.arc) * swept() \
		and game.PrototypeIsClear(raider.global_position, enemy.global_position)


# The Enemy that the Raider aims at, and so the one that shows the outline.
func aimed_at() -> Dictionary:
	var best := {}
	var least := deg_to_rad(75)
	for grid in grids:
		if not grid.alive or grid.shown < 0.3:
			continue
		var to_enemy: Vector2 = grid.enemy.position - raider.position
		var off := absf(angle_difference(raider.Aim, to_enemy.angle())) + to_enemy.length() / (30 * TILE)
		if off < least:
			least = off
			best = grid
	return best


func is_in_reach(grid: Dictionary) -> bool:
	return raider.position.distance_to(grid.enemy.position) <= WEAPONS[weapon].reach * TILE


# ---- the friend, to try out two Raiders alone. Enemies ignore it.

func move_friend(delta: float) -> void:
	var attacks := friend_does >= 2
	var target := {}
	for grid in grids:
		var away: float = friend_at.distance_to(grid.enemy.position) if grid.alive else INF
		if away < 12 * TILE and (not attacks or grid.shown > 0.5) and game.PrototypeIsClear(friend_at, grid.enemy.position) \
				and (target.is_empty() or away < friend_at.distance_to(target.enemy.position)):
			target = grid
	if friend_at.distance_to(raider.position) > 12 * TILE:
		friend_at = raider.position
	var wanted: Vector2 = raider.position + Vector2.from_angle(raider.Aim + 2.0) * 2 * TILE
	var sees := raider.position
	if attacks and not target.is_empty():
		# On the other side of the Enemy, so that it reaches other Sections than the Raider.
		var opposite: Vector2 = target.enemy.position + raider.position.direction_to(target.enemy.position) * 2.5 * TILE
		if game.PrototypeIsClear(target.enemy.position, opposite):
			wanted = opposite
			sees = target.enemy.position
	if game.PrototypeIsClear(sees, wanted) and friend_at.distance_to(wanted) > TILE:
		friend_at = friend_at.move_toward(wanted, delta * TILE * (3.7 if friend_does == 1 else 6))
	var aim: float = raider.Aim if target.is_empty() else friend_at.angle_to_point(target.enemy.position)
	friend_aim = rotate_toward(friend_aim, aim, delta * 4)
	friend_beam.position = friend_at
	friend_beam.rotation = friend_aim
	switch(friend_beam, friend_does == 1 and not target.is_empty())
	friend_wait -= delta
	if attacks and friend_wait <= 0 and not target.is_empty() and friend_at.distance_to(target.enemy.position) < 6 * TILE:
		var which := friend_does - 2
		var mode := best_mode(target, target.friend_block, which)
		if not judge(target, target.friend_block, which, mode).fills.is_empty():
			# A little slower than a player, because it always chooses well.
			friend_wait = WEAPONS[which].every * 1.5
			shoot(friend_at, friend_at.angle_to_point(target.enemy.position), which, mode, false)


# ---- drawing

func draw_over() -> void:
	for grid in grids:
		if grid.alive and grid.white > 0 and grid.shown > 0:
			draw_grip(grid)
		if is_instance_valid(grid.enemy) and grid.burst > 0:
			var out: float = 1 - pow(grid.burst / BURST_SECONDS, 2)
			var at: Vector2 = grid.enemy.get_node("Figure").global_position
			var size: float = KINDS[grid.kind][2]
			over.draw_circle(at, 15 * size, Color(1, 0.95, 1, 0.8 * (1 - out)))
			over.draw_arc(at, (14 + 34 * out) * size, 0, TAU, 32, Color(1, 0.95, 1, 1 - out * out), 6)
	for link in links:
		if link.left < SPREAD_SECONDS - SPREAD_WAITS:
			over.draw_line(link.from, link.to, Color(SPREAD_COLOUR, link.left / SPREAD_SECONDS), 4)
	if swing_left > 0:
		draw_swing()
	if friend_does > 0:
		over.draw_circle(friend_at, 9, FRIEND)
		over.draw_line(friend_at, friend_at + Vector2.from_angle(friend_aim) * 14, FRIEND, 3)
	for bolt in bolts:
		var back: Vector2 = Vector2.from_angle(bolt.aim) * 5
		for step in 4:
			over.draw_rect(Rect2((bolt.at - back * step).snapped(Vector2.ONE * 2) - Vector2.ONE * (4 - step), Vector2.ONE * 2 * (4 - step)),
				Color((VIOLET if bolt.mine else FRIEND).lightened(0.6 - 0.15 * step), 1 - 0.2 * step))


# In whole art pixels, so that it fits the style.
func draw_swing() -> void:
	var share := swept()
	var reach: float = WEAPONS[swing_weapon].reach * TILE
	for step in range(0, 48):
		var at := step / 47.0
		if at > share:
			break
		var direction := Vector2.from_angle(raider.Aim + (at - 0.5) * deg_to_rad(WEAPONS[swing_weapon].arc) * swing_side)
		var fade := clampf(1 - (share - at) * 1.4, 0, 1)
		for out in range(16, int(reach) - 2, 2):
			var edge := out / reach
			var spot: Vector2 = (raider.get_node("Figure").global_position + direction * out).snapped(Vector2.ONE * 2)
			over.draw_rect(Rect2(spot, Vector2.ONE * 2), Color(VIOLET.lightened(0.5 * edge), fade * edge * edge))


# The Modes of the Weapon in hand, at the bottom of the screen.
func draw_bar() -> void:
	var modes := modes_of(weapon)
	var cell := 5.0
	var step := BLOCK * cell + 14
	var view := bar.get_viewport_rect().size
	var left := view.x / 2 - (modes.size() * step - 14) / 2
	for mode in modes.size():
		var corner := Vector2(left + mode * step, view.y - 58)
		var is_on_now := mode == mode_now()
		bar.draw_rect(Rect2(corner - Vector2.ONE * 4, Vector2.ONE * (BLOCK * cell + 7)), Color(PLATE, 0.85))
		if is_on_now:
			bar.draw_rect(Rect2(corner - Vector2.ONE * 4, Vector2.ONE * (BLOCK * cell + 7)), VIOLET.lightened(0.3), false, 2)
		for spot in modes[mode]:
			bar.draw_rect(Rect2(corner + Vector2(spot) * cell, Vector2.ONE * (cell - 1)), Color(VIOLET.lightened(0.35), 1.0 if is_on_now else 0.4))
	bar.draw_string_outline(ThemeDB.fallback_font, Vector2(left - 92, view.y - 34), WEAPONS[weapon].name, HORIZONTAL_ALIGNMENT_LEFT, -1, 16, 5, Color.BLACK)
	bar.draw_string(ThemeDB.fallback_font, Vector2(left - 92, view.y - 34), WEAPONS[weapon].name, HORIZONTAL_ALIGNMENT_LEFT, -1, 16)


func draw_overlay() -> void:
	var view := game.get_viewport()
	var zoom := overlay.scale.x
	var target := aimed_at()
	for grid in grids:
		if not grid.alive or grid.shown <= 0:
			continue
		var cell: float = [5, 4, 4][grid.blocks - 1]
		var body: Vector2 = view.get_canvas_transform() * grid.enemy.get_node("Figure").global_position / zoom
		var radius: float = 14 * KINDS[grid.kind][2] + 4
		# Below the Enemy while the Raider is right above it, or the grid would hide them in a close fight.
		var to_raider: Vector2 = raider.position - grid.enemy.position
		var is_in_the_way: bool = to_raider.y < 0 and to_raider.y > -5 * TILE and absf(to_raider.x) < 1.8 * TILE
		grid.side = move_toward(grid.get("side", -1.0), 1.0 if is_in_the_way else -1.0, 0.15)
		grid.outlined = 0.0 if grid != target else 1.0 if is_in_reach(grid) else 0.55
		draw_grid(grid, body + Vector2(0, grid.side * (radius + 4 + grid.size * cell / 2)), cell)
		if grid.word_left > 0 and grid.word != "":
			overlay.draw_string(ThemeDB.fallback_font, body + Vector2(radius + 3, 3), grid.word, HORIZONTAL_ALIGNMENT_LEFT, -1, 12,
				Color(Color.WHITE, minf(1, grid.word_left * 3)))


func draw_grid(grid: Dictionary, middle: Vector2, cell: float) -> void:
	var size: int = grid.size
	var alpha: float = grid.shown
	var corner := (middle - Vector2.ONE * size * cell / 2).round()
	corner.y = maxf(4, corner.y)
	var gap := 1.0 if cell >= 4 else 0.0
	var whole := Rect2(corner - Vector2.ONE, Vector2.ONE * (size * cell + 2 - gap))
	overlay.draw_rect(whole, Color(PLATE, PLATE.a * alpha))
	if grid.held:
		overlay.draw_rect(whole.grow(1), Color(1, 0.9, 0.7, alpha), false, 1)
	var open := {}
	for pattern in grid.patterns:
		for spot in pattern.cells:
			open[spot] = true
	var finished := {}
	for pattern in grid.patterns:
		if pattern.complete:
			for spot in pattern.cells:
				finished[spot] = true
	var flicker := int(clock * 7)
	for spot in grid.starts:
		var colour := Color.TRANSPARENT
		if grid.done.has(spot):
			colour = FILLED if finished.has(spot) else FILLED.darkened(0.4)
		elif is_settled(grid, spot):
			colour = REVEALED if open.has(spot) else Color.TRANSPARENT
		elif grid.reveal > grid.starts[spot]:
			colour = NOISE if hash(Vector3i(spot.x, spot.y, flicker)) % 5 < 3 else HIDDEN
		else:
			colour = HIDDEN
		if grid.flash.has(spot):
			colour = FILLED.lerp(Color.WHITE, clampf(grid.flash[spot] * 2, 0, 1))
		if grid.spread.has(spot):
			var waits: bool = grid.spread[spot] > SPREAD_SECONDS - SPREAD_WAITS
			colour = REVEALED if waits else colour.lerp(SPREAD_COLOUR, clampf(grid.spread[spot] * 5, 0, 1))
		if colour.a > 0:
			var box := Rect2(corner + Vector2(spot) * cell, Vector2.ONE * (cell - gap))
			overlay.draw_rect(box, Color(colour, alpha))
			if grid.cue > 0 and open.has(spot) and not grid.done.has(spot):
				var light := cue_light(grid, spot) * alpha
				if light > 0:
					overlay.draw_rect(box.grow(2), Color(1, 1, 1, 0.3 * light))
					overlay.draw_rect(box.grow(0.5), Color(1, 1, 1, 0.8 * light))
	if grid.cue > 0:
		overlay.draw_rect(whole.grow(1), Color(1, 1, 1, sin(PI * grid.cue / CUE_SECONDS) * 0.9 * alpha), false, 1)
	for seam in range(1, grid.blocks):
		var along := seam * BLOCK * cell - gap
		overlay.draw_rect(Rect2(corner + Vector2(along, 0), Vector2(1, size * cell - gap)), Color(SEAM, alpha))
		overlay.draw_rect(Rect2(corner + Vector2(0, along), Vector2(size * cell - gap, 1)), Color(SEAM, alpha))
	if grid.outlined > 0:
		draw_outline(grid, corner, cell, alpha * grid.outlined)


# How much the cue lights up the white cells now, from 0 to 1.
func cue_light(grid: Dictionary, _spot: Vector2i) -> float:
	return 0.6 * sin(PI * (1 - grid.cue / CUE_SECONDS))


# The Section that one would hit, with one's own shape in it. Brightest are the cells that the attack would fill.
func draw_outline(grid: Dictionary, corner: Vector2, cell: float, alpha: float) -> void:
	var result := judge(grid, grid.block, weapon, mode_now())
	var gap := 1.0 if cell >= 4 else 0.0
	var effective := is_effective(grid, grid.block, weapon, mode_now(), result)
	for spot in result.covers if effective or values.shows == 0 else {}:
		var fits: bool = spot in result.fills
		# Filled cells must go on looking filled.
		if not grid.flash.has(spot) and not grid.spread.has(spot):
			overlay.draw_rect(Rect2(corner + Vector2(spot) * cell, Vector2.ONE * (cell - gap)),
				Color(VIOLET.lightened(0.25) if fits else VIOLET, (0.85 if fits else 0.2 if grid.done.has(spot) else 0.55) * alpha))
	var tells: bool = values.tells == 1 and effective
	overlay.draw_rect(Rect2(corner + Vector2(corner_of(grid, grid.block)) * cell - Vector2.ONE, Vector2.ONE * (BLOCK * cell + 2 - gap)),
		Color(Color(1, 0.9, 0.35) if tells else VIOLET.lightened(0.45), alpha), false, 3.0 if tells else 2.0)


# ---- keys

func _input(event: InputEvent) -> void:
	if not is_instance_valid(raider):
		return
	if event is InputEventMouseButton and event.pressed:
		match event.button_index:
			MOUSE_BUTTON_RIGHT, MOUSE_BUTTON_WHEEL_DOWN: turn_mode(1)
			MOUSE_BUTTON_WHEEL_UP: turn_mode(-1)
	if event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_1, KEY_2, KEY_3, KEY_4: mode_in[weapon] = mini(event.physical_keycode - KEY_1, modes_of(weapon).size() - 1)
			KEY_UP: chosen = posmod(chosen - 1, KNOBS.size())
			KEY_DOWN: chosen = (chosen + 1) % KNOBS.size()
			KEY_LEFT: turn(-1)
			KEY_RIGHT: turn(1)
			KEY_TAB: weapon = (weapon + 1) % WEAPONS.size()
			KEY_C:
				cast = (cast + 1) % CASTS.size()
				renew()
			KEY_X: renew()
			KEY_B: friend_does = (friend_does + 1) % FRIEND_DOES.size()
			KEY_Q: lantern = not lantern
			KEY_L:
				room_light = not room_light
				apply_room()
			KEY_H: help = not help


func turn(by: int) -> void:
	var knob: Array = KNOBS[chosen]
	set_knob(knob[0], knob[2][clampi(knob[2].find(get_knob(knob[0])) + by, 0, knob[2].size() - 1)])


# The Stagger and the push belong to the Weapon in hand.
func get_knob(key: String) -> Variant:
	match key:
		"stagger": return stagger_of[weapon]
		"push": return push_of[weapon]
	return values[key]


func set_knob(key: String, value: Variant) -> void:
	match key:
		"stagger": stagger_of[weapon] = value
		"push": push_of[weapon] = value
		_:
			var is_new: bool = values[key] != value
			values[key] = value
			if not is_new:
				return
			# No Weapon's full shape fits on a Pattern that is drawn by hand.
			var must_switch: bool = key == "effective" and value == 3 and values.source == 0
			if must_switch:
				values.source = 2
			if must_switch or key == "source" or key == "modes" and values.source > 0:
				renew()


func describe() -> String:
	var lines := ["Right click: next Mode   (also wheel, 1 to 4)", "Left click: attack   Tab: Weapon (%s)" % WEAPONS[weapon].name, "Hold Shift: focus the beam",
		"C: Enemies (%s)   X: start over" % " + ".join(CASTS[cast]), "B: friend (%s)" % FRIEND_DOES[friend_does],
		"Q: lamp %s   L: room light %s   H: hide this" % ["on" if lantern else "off", "on" if room_light else "off"], "", "Arrow keys: choose and change"]
	for index in KNOBS.size():
		var knob: Array = KNOBS[index]
		var value = get_knob(knob[0])
		var reads: String = knob[3][knob[2].find(value)] if knob[3] is Array else str(value).trim_suffix(".0") + knob[3]
		lines.append("%s %s: %s" % [">" if index == chosen else "   ", knob[1].replace("WEAPON", WEAPONS[weapon].name), reads])
	lines.append_array(["", "Now: %d hits, %d Effective, %d Strikes taken" % [fight.hits, fight.effective, raider.PrototypeStrikes - fight.strikes]])
	if not results.is_empty():
		lines.append("Last fights:")
		lines.append_array(results)
	return "\n".join(lines)


# ---- playing by itself

var bot_focuses := false
var bot_until := 0.0
var bot_plan := 0
var bot_chooses := false
var bot_side := 1.0
var bot_stuck := 0
var bot_was := Vector2.ZERO
var tally := []
var late := 0

func play_by_itself() -> void:
	if waiting > 0 or clock > bot_until:
		if clock > bot_until:
			if bot_until > 0:
				late += 1
				for grid in grids:
					if grid.alive:
						print("LATE Raider ", raider.position / TILE, ", Enemy ", grid.enemy.position / TILE, " ", grid.enemy.State, ", reveal ", snappedf(grid.reveal, 0.01), ", shown ", grid.shown, ", Section ", grid.block,
							", unfinished ", range(grid.blocks * grid.blocks).filter(func(block): return is_unfinished(grid, block)), ", focuses ", bot_focuses, ", clear ", game.PrototypeIsClear(raider.position, grid.enemy.position), ", hits ", fight.hits)
			next_plan()
		elif waiting < 0.1:
			next_plan()
		return
	var alive := grids.filter(func(grid): return grid.alive)
	if alive.is_empty():
		return
	alive.sort_custom(func(a, b): return a.enemy.position.distance_to(raider.position) < b.enemy.position.distance_to(raider.position))
	var target: Dictionary = alive[0]
	var enemy: Node2D = target.enemy
	var away: float = enemy.position.distance_to(raider.position) / TILE
	var clear: bool = game.PrototypeIsClear(raider.position, enemy.position)
	var reach: float = WEAPONS[weapon].reach
	raider.PrototypeAim = raider.position.angle_to_point(enemy.position)
	# In the grip of the beam it is no danger, but once it is free an attack has to stop it.
	var comes: bool = (target.slow_left <= 0 or target.kind == "Boss") and (enemy.State == "lunging" or enemy.State == "winding up" and away < 3)
	bot_focuses = clear and target.reveal < 0.99 and not comes and away > 2.2 and away < values.reach
	var ready: bool = target.reveal > 0.95
	press("fire", not bot_focuses and clear and (away < minf(reach + 0.3, 7) and (ready or away < 2.3) or enemy.State == "lunging"))
	var walk := Vector2.ZERO
	if away > (values.reach - 1.5 if not ready else minf(reach - 0.6, 3)):
		walk = raider.position.direction_to(enemy.position)
	# Nothing left on this side, so it goes round to another one.
	if ready and away < maxf(reach, 3) + 1 and not is_unfinished(target, target.block):
		walk = raider.position.direction_to(enemy.position).rotated((1.35 if away > 1.6 else 1.8) * bot_side)
		if raider.position.distance_to(bot_was) < 0.4:
			bot_stuck += 1
			if bot_stuck > 20:
				bot_side = -bot_side
				bot_stuck = 0
		else:
			bot_stuck = 0
	bot_was = raider.position
	if not clear:
		# Round whatever is in the way, now on one side and now on the other.
		walk = raider.position.direction_to(enemy.position).rotated(1.3 if int(clock / 2) % 2 == 0 else -1.3)
	press("move_right", walk.x > 0.3)
	press("move_left", walk.x < -0.3)
	press("move_down", walk.y > 0.3)
	press("move_up", walk.y < -0.3)


# How the bot changes Modes: blindly with every attack, or always to the one that fills the most.
func bot_choose() -> void:
	if bot_chooses:
		var target := aimed_at()
		if not target.is_empty():
			mode_in[weapon] = best_mode(target, target.block, weapon)
	else:
		turn_mode(1)


func press(action: String, on: bool) -> void:
	if on:
		Input.action_press(action)
	else:
		Input.action_release(action)


# PROTOTYPE_AUTOPLAY names the numbers of the casts, such as 0,4. Each is fought with every Weapon, blindly and choosing, alone and with a friend.
func next_plan() -> void:
	var plans := []
	for which in OS.get_environment("PROTOTYPE_AUTOPLAY").split(","):
		for tool in ([OS.get_environment("PROTOTYPE_WEAPON").to_int()] if OS.has_environment("PROTOTYPE_WEAPON") else range(WEAPONS.size())):
			for chooses in [false, true]:
				for friend in [0] if OS.has_environment("PROTOTYPE_ALONE") else [0, 2 + (tool + 1) % WEAPONS.size()]:
					plans.append([which.to_int(), tool, chooses, friend])
	var rounds := 4
	if bot_plan == 0:
		# Such as PROTOTYPE_SET=effective=2,close=0
		for one in OS.get_environment("PROTOTYPE_SET").split(",", false):
			values[one.get_slice("=", 0)] = one.get_slice("=", 1).to_float() if "." in one else one.get_slice("=", 1).to_int()
	if bot_plan > 0 and bot_plan % rounds == 0:
		var plan: Array = plans[bot_plan / rounds - 1]
		var sums := [0.0, 0.0, 0.0, 0.0, 0.0, 0.0]
		for one in tally:
			for index in 6:
				sums[index] += float(one[index]) / tally.size()
		print("RESULT %-16s %-7s %-7s friend %-8s | %5.1f s, %5.1f hits, %3.0f%% Effective, %4.1f Strikes, stopped %3.0f%%, friend hits %4.1f, too long %d of %d" % (
			["+".join(CASTS[plan[0]]), WEAPONS[plan[1]].name, "chooses" if plan[2] else "flicks", FRIEND_DOES[plan[3]]] + sums + [late, rounds]))
		tally.clear()
		late = 0
	if bot_plan / rounds >= plans.size():
		get_tree().quit()
		return
	var now: Array = plans[bot_plan / rounds]
	cast = now[0]
	weapon = now[1]
	bot_chooses = now[2]
	friend_does = now[3]
	raider.position = Vector2(640, 384)
	friend_at = raider.position
	renew()
	bot_until = clock + 60
	bot_plan += 1


# Saves a picture of each moment that has to be readable into the folder that the environment variable names.
var taken := {}

func take_pictures() -> void:
	if clock > 60:
		get_tree().quit()
	var target := aimed_at()
	if target.is_empty():
		return
	if target.reveal > 0.99 and target.shown > 0.9 and is_in_reach(target):
		keep_picture("outline-%s" % target.kind)
		if target.done.size() > 12 and target.burst <= 0:
			keep_picture("half-done-%s" % target.kind)
	if target.spread.values().any(func(left): return left < SPREAD_SECONDS - SPREAD_WAITS - 0.03 and left > 0.2) or not links.is_empty() and links[0].left < 0.3:
		keep_picture("spread-%s" % target.kind)
	if target.burst > 0 and target.burst < BURST_SECONDS * 0.7:
		keep_picture("effective-%s" % target.kind)


func keep_picture(called: String) -> void:
	if taken.has(called):
		return
	taken[called] = true
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_png("%s/%s.png" % [OS.get_environment("PROTOTYPE_PICTURES"), called.to_lower()])


