extends Node
# PROTOTYPE, throwaway. Never merge this.
# Question: how does Staggering an Enemy feel good without being overpowered? (issue #163)
#   prototype\play.cmd   builds it and starts it
# Keys 1 to 5 load five whole rules. The arrow keys change single values of the rule. The keys are on the screen.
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

# Each value of the rule: its name, what it can be, and how that reads.
const KNOBS := [
	["trigger", "What Staggers", [0, 1, 2, 3, 4], ["every hit", "a hit that fills something", "completing a Pattern", "a hit while it growls or lunges", "nothing"]],
	["seconds", "How long", [0.3, 0.4, 0.6, 0.9, 1.2, 1.6, 2.0, 2.5], []],
	["flinch", "Other hits that fill", [0, 1], ["only fill", "make it flinch (0.15 s, breaks off a Strike)"]],
	["again", "Again", [0.0, 1.5, 3.0, 5.0, -1.0], ["at once", "after 1.5 s", "after 3 s", "after 5 s", "at once, but half as long each time"]],
	["after", "Afterwards it", [0, 1, 2], ["Retreats", "stays in the fight", "Strikes back at once"]],
	["push", "A Stagger pushes it", [0.0, 0.5, 1.0, 2.0], ["not", "half a tile", "1 tile", "2 tiles"]],
	["strong", "Stronger Enemies", [0, 1, 2], ["the same", "shorter: Elite two thirds, Boss a third", "Boss only flinches"]],
	["slow", "The beam slows to", [1.0, 0.5, 0.3, 0.2, 0.15, 0.1, 0.05], ["100% (not at all)", "50%", "30%", "20%", "15%", "10%", "5%"]],
	["all", "The beam slows", [1, 0], ["everything, also its growl and lunge", "only how it moves about"]],
	["linger", "It stays slow after the beam for", [0.0, 0.5, 1.0, 2.0], ["0 s", "0.5 s", "1 s", "2 s"]],
	["reach", "Beam's length", [3.0, 4.0, 5.0, 6.0, 7.0, 9.0, 13.0], ["3 tiles", "4 tiles", "5 tiles", "6 tiles", "7 tiles", "9 tiles", "13 tiles"]],
	["width", "Beam's width", [16.0, 24.0, 32.0, 45.0, 60.0, 80.0], ["16 degrees", "24 degrees", "32 degrees", "45 degrees", "60 degrees", "80 degrees"]],
	["shake", "The beam shakes", [0, 1, 2, 3], ["not", "a little", "clearly", "strongly"]],
	["lamp_reach", "Lamp's length", [9.0, 12.0, 15.0, 18.0, 24.0], ["9 tiles", "12 tiles", "15 tiles", "18 tiles", "24 tiles"]],
	["lamp_width", "Lamp's width", [70.0, 90.0, 110.0, 140.0], ["70 degrees", "90 degrees", "110 degrees", "140 degrees"]],
	["pace", "Enemies' speed outside it", [1.0, 0.85, 0.7, 0.5], ["100%", "85%", "70%", "50%"]],
	["cells", "A sword hit fills", [4, 6, 9, 99], ["4 cells", "6 cells", "9 cells", "a whole Pattern"]],
	["core", "Lantern's bright core", [0, 1], ["off", "on (3 tiles)"]],
]
const RULES := [
	["Like today", "Every hit Staggers, then it Retreats.",
		{"trigger": 0, "seconds": 0.6, "flinch": 0, "again": 0.0, "after": 0, "push": 0.0}],
	["Short and often", "Each hit that fills something Staggers briefly. It stays in the fight.",
		{"trigger": 1, "seconds": 0.4, "flinch": 0, "again": 1.5, "after": 1, "push": 0.0}],
	["Break a Pattern", "Only completing a Pattern Staggers, but for long. Other hits do not stop it at all.",
		{"trigger": 2, "seconds": 1.6, "flinch": 0, "again": 0.0, "after": 0, "push": 0.5}],
	["Flinch, then break", "Each hit that fills makes it flinch, completing a Pattern Staggers for long.",
		{"trigger": 2, "seconds": 1.6, "flinch": 1, "again": 0.0, "after": 1, "push": 0.5}],
	["Counter", "Only a hit while it growls or lunges Staggers. Timing is everything.",
		{"trigger": 3, "seconds": 1.2, "flinch": 0, "again": 0.0, "after": 1, "push": 0.0}],
]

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

# Warm like fire, and the beam a little lighter.
const LAMP_COLOUR := Color(1.0, 0.68, 0.38)
const BEAM_COLOUR := Color(1.0, 0.75, 0.47)
# In degrees to either side, for each value of "The beam shakes".
const SWAY := [0.0, 2.0, 5.0, 9.0]
const JITTER := [0.0, 0.7, 1.5, 2.5]
# How far an Enemy in the beam vibrates, in art pixels.
const VIBRATES_BY := 1.5

const SWING_EVERY := 0.5
const SWING_SECONDS := 0.2
const SWING_ARC := deg_to_rad(130)
const SWING_REACH := 2.0 * TILE

var values := {"slow": 0.1, "all": 1, "linger": 0.0, "reach": 7.0, "shake": 2, "width": 45.0, "lamp_reach": 18.0, "lamp_width": 110.0, "pace": 1.0, "cells": 4, "strong": 0, "core": 1}
var rule := 0
var changed := false
var chosen := 0
var cast := 0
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

# Plays by itself without a window, to check that each rule works:   PROTOTYPE_AUTOPLAY=1 godot --headless --fixed-fps 60 --path . -- --host
var autoplay := OS.has_environment("PROTOTYPE_AUTOPLAY")


func _ready() -> void:
	load_rule(3)


func load_rule(which: int) -> void:
	rule = which
	changed = false
	values.merge(RULES[which][2], true)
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
	if grid.alive and grid.held:
		var beat := int(clock * 30)
		if grid.get("beat", -1) == beat:
			return
		grid.beat = beat
		by = Vector2.from_angle(randf() * TAU) * VIBRATES_BY
	for part in ["Figure/Body", "Figure/Head"]:
		grid.enemy.get_node(part).position = by


# A white, see-through copy of its body that pulses.
func draw_grip(grid: Dictionary) -> void:
	var body: Polygon2D = grid.enemy.get_node("Figure/Body")
	over.draw_set_transform_matrix(body.global_transform)
	over.draw_colored_polygon(body.polygon, Color(1, 1, 1, (0.33 + 0.27 * sin(clock * 14)) * grid.shown))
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
	text = Label.new()
	text.position = Vector2(10, 8)
	text.add_theme_font_size_override("font_size", 11)
	text.add_theme_constant_override("outline_size", 5)
	text.add_theme_color_override("font_outline_color", Color.BLACK)
	layer.add_child(text)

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
	swoosh.stream = make_sound(0.2, false)
	swoosh.volume_db = -8
	hum = AudioStreamPlayer.new()
	hum.stream = make_sound(1.0, true)
	hum.volume_db = -14
	for sound in [swoosh, hum]:
		game.add_child(sound)
	apply_room()
	renew()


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
func make_sound(seconds: float, is_hum: bool) -> AudioStreamWAV:
	var rate := 22050
	var data := PackedByteArray()
	data.resize(int(seconds * rate) * 2)
	var smooth := 0.0
	for at in int(seconds * rate):
		var time := at / float(rate)
		var share := time / seconds
		var value := 0.0
		if is_hum:
			# Whole numbers of waves per second, so that it loops without a click.
			value = sin(TAU * 70 * time) * (0.55 + 0.45 * signf(sin(TAU * 24 * time))) * 0.7 + sin(TAU * 140 * time) * 0.2
		else:
			smooth = lerpf(smooth, randf_range(-1, 1), lerpf(0.5, 0.12, share))
			value = smooth * sin(PI * share) * 1.6
		data.encode_s16(at * 2, int(clampf(value, -1, 1) * 32000))
	var sound := AudioStreamWAV.new()
	sound.format = AudioStreamWAV.FORMAT_16_BITS
	sound.mix_rate = rate
	sound.data = data
	if is_hum:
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
	fight = {"seconds": 0.0, "stopped": 0.0, "staggers": 0, "hits": 0, "strikes": raider.PrototypeStrikes, "begun": false}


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
		enemy.get_node(part).color = enemy.get_node(part).color.darkened(0.55)
	var grid := {"enemy": enemy, "kind": kind, "blocks": KINDS[kind][0], "alive": true, "shown": 0.0, "held": false,
		"reveal": 0.0, "alone": 0.0, "done": {}, "flash": {}, "patterns": [], "starts": {}, "settles": {},
		"staggered": 0.0, "of": 1.0, "immune": 0.0, "again": 1.0, "since": 99.0, "word": "", "word_left": 0.0}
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
	enemy.PrototypeOnHit = func(): hit(grid, raider, ceili(values.cells / 2.0), raider.position)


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
	grid.slow_left = values.linger if grid.held else maxf(0, grid.get("slow_left", 0.0) - delta)
	var slowed: float = values.slow if grid.held or grid.slow_left > 0 else 1.0
	enemy.PrototypeTime = slowed if values.all else 1.0
	enemy.PrototypeSpeed = values.pace * (1.0 if values.all else slowed)
	grid.shown = move_toward(grid.shown, 1.0 if seen else 0.0, delta * 5)
	grid.staggered = maxf(0, grid.staggered - delta)
	if grid.staggered <= 0:
		grid.immune = maxf(0, grid.immune - delta)
		grid.since += delta
		if grid.since > 6:
			grid.again = 1.0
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


# ---- what a hit does: this is what the prototype is about

func hit(grid: Dictionary, by: Node2D, cells: int, from: Vector2) -> void:
	if not grid.alive:
		return
	var enemy: Node2D = grid.enemy
	var is_striking: bool = enemy.State in ["winding up", "lunging"]
	fight.hits += 1
	grid.alone = 0.0
	var filled := fill(grid, cells)
	var completes := false
	for pattern in grid.patterns:
		if not pattern.complete and pattern.cells.all(func(cell): return grid.done.has(cell)):
			pattern.complete = true
			completes = true
			for cell in pattern.cells:
				grid.flash[cell] = 0.5
	if grid.patterns.all(func(pattern): return pattern.complete):
		die(grid)
		return

	var staggers: bool = [true, filled > 0, completes, is_striking, false][values.trigger]
	var seconds: float = values.seconds
	if grid.kind == "Boss" and values.strong == 2:
		staggers = false
	elif values.strong == 1:
		seconds *= {"Weak": 1.0, "Strong": 1.0, "Elite": 0.67, "Boss": 0.33}[grid.kind]
	if values.again < 0:
		seconds *= grid.again
	if staggers and grid.immune <= 0:
		if values.again < 0:
			grid.again *= 0.5
		grid.since = 0.0
		grid.immune = maxf(0, values.again)
		grid.staggered = seconds
		grid.of = seconds
		fight.staggers += 1
		enemy.PrototypeStagger(by, seconds, values.after)
		enemy.PrototypePush(from.direction_to(enemy.position) * values.push * TILE)
		say(grid, "Staggered")
	elif grid.staggered > 0:
		# It goes on as it was: a hit in between neither ends it nor makes it longer.
		enemy.PrototypeShrugOff(by)
	elif filled > 0 and (values.flinch or grid.kind == "Boss" and values.strong == 2):
		enemy.PrototypeFlinch(by, FLINCH_SECONDS)
		say(grid, "flinch")
	else:
		enemy.PrototypeShrugOff(by)
		say(grid, "hidden by the Ward" if filled == 0 else "not Staggered again yet" if staggers else "")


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
		results.push_front("%s%s, %s:\n   %.0f s, %d hits, %d Staggers (%.0f%% of the time), %d Strikes%s" % [
			RULES[rule][0], "*" if changed else "", "+".join(CASTS[cast]), fight.seconds, fight.hits, fight.staggers,
			100 * fight.stopped / maxf(0.1, fight.seconds), strikes, " (Downed)" if strikes >= 3 else ""])
		results.resize(1)
		if autoplay:
			print("RESULT ", results[0].replace("\n  ", ""))
		fight.begun = false
		waiting = 2.5


func count_fight(delta: float) -> void:
	var alive := grids.filter(func(grid): return grid.alive)
	if alive.is_empty():
		return
	fight.begun = fight.begun or alive.any(func(grid): return grid.reveal > 0.1)
	if fight.begun:
		fight.seconds += delta
		# With several Enemies, the share of them that are stopped.
		fight.stopped += delta * alive.filter(func(grid): return grid.staggered > 0).size() / alive.size()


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
			hit(grid, raider, values.cells, raider.position)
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
		hit(target, raider, ceili(values.cells / 2.0), friend_at)


# ---- drawing

func draw_over() -> void:
	for grid in grids:
		if grid.alive and grid.held and grid.shown > 0:
			draw_grip(grid)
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
		elif grid.immune > 0:
			overlay.draw_arc(body, radius, -PI / 2, -PI / 2 + TAU * grid.immune / maxf(0.1, values.again), 32, Color(0.6, 0.6, 0.6, 0.7), 1)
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
			KEY_1, KEY_2, KEY_3, KEY_4, KEY_5: load_rule(event.physical_keycode - KEY_1)
			KEY_UP: chosen = posmod(chosen - 1, KNOBS.size())
			KEY_DOWN: chosen = (chosen + 1) % KNOBS.size()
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


func turn(by: int) -> void:
	var knob: Array = KNOBS[chosen]
	values[knob[0]] = knob[2][posmod(knob[2].find(values[knob[0]]) + by, knob[2].size())]
	changed = true
	apply_room()


func describe() -> String:
	var lines := ["PROTOTYPE   Rule %d: %s%s   (keys 1-5)" % [rule + 1, RULES[rule][0], " (changed)" if changed else ""],
		RULES[rule][1], ""]
	for index in KNOBS.size():
		var knob: Array = KNOBS[index]
		var at: int = knob[2].find(values[knob[0]])
		lines.append("%s %s: %s" % [">" if index == chosen else "   ", knob[1], knob[3][at] if at < knob[3].size() else "%.1f s" % knob[2][at]])
	lines.append_array(["Arrow keys: up/down choose, left/right change", "",
		"Left click attacks    Tab/wheel  Weapon: %s" % ("sword" if sword else "Shots, half as many cells"),
		"Shift  Focus    Q  Lantern: %s    L  Room light: %s" % ["on" if lantern else "off", "on" if room_light else "off"],
		"C  Enemies: %s    X  start over" % "+".join(CASTS[cast]),
		"B  friend: %s    H  hide this" % ["none", "Focuses", "attacks from afar"][friend_does],
		"Strikes taken in this fight: %d of 3" % (raider.PrototypeStrikes - fight.strikes), ""])
	lines.append_array(results)
	return "\n".join(lines)


# ---- playing by itself

var bot_focuses := false
var bot_until := 0.0
var bot_plan := 0

func play_by_itself() -> void:
	if waiting > 0 or clock > bot_until:
		if clock > bot_until:
			if bot_until > 0:
				print("TIMEOUT ", RULES[rule][0], " ", CASTS[cast], " after %.0f s, " % fight.seconds, fight)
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
	var comes: bool = enemy.State == "lunging" or enemy.State == "winding up" and away < 3
	bot_focuses = clear and target.reveal < 0.95 and not comes and away > 2.2 and away < values.reach
	press("fire", not bot_focuses and (away < 2.3 or enemy.State == "lunging"))
	var walk := Vector2.ZERO
	if away > (values.reach - 1.5 if target.reveal < 0.95 else 1.4):
		walk = raider.position.direction_to(enemy.position)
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
	# One rule, whose number the environment variable gives, against each cast that matters, three times.
	var casts := [0, 1, 2, 4]
	var rounds := 3
	var only := OS.get_environment("PROTOTYPE_AUTOPLAY").to_int() - 1
	if bot_plan >= casts.size() * rounds:
		get_tree().quit()
		return
	cast = casts[bot_plan / rounds]
	load_rule(only % RULES.size())
	if only == RULES.size():
		# To compare with: nothing Staggers.
		values.trigger = 4
		changed = true
	friend_does = 0
	raider.position = Vector2(640, 384)
	bot_until = clock + 90
	bot_plan += 1


# Saves a picture of each moment that has to be readable into the folder that the environment variable names.
var taken := {}

func take_pictures() -> void:
	var now := ""
	if clock > 25:
		get_tree().quit()
	if swing_left > 0 and swing_left < 0.1:
		now = "swing"
	elif wide.IsOn and clock < 1:
		now = "lamp"
	elif focused.IsOn and grids.any(func(grid): return grid.held and grid.reveal > 0.3 and grid.reveal < 0.7):
		now = "beam"
	elif grids.any(func(grid): return grid.staggered > 0.2 and grid.staggered < grid.of - 0.15):
		now = "staggered"
	elif grids.any(func(grid): return grid.alive and grid.word == "flinch" and grid.word_left > 0.3):
		now = "flinch"
	if now != "" and taken.get(now, 0) < 2 and clock > taken.get(now + "_at", -9.0) + 1.5:
		taken[now] = taken.get(now, 0) + 1
		taken[now + "_at"] = clock
		await RenderingServer.frame_post_draw
		get_viewport().get_texture().get_image().save_png("%s/%s_%d.png" % [OS.get_environment("PROTOTYPE_PICTURES"), now, taken[now]])
