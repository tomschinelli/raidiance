extends Node
# PROTOTYPE, throwaway. Never merge this.
# Question: does the sword of light feel like it really hits something, and does it look like light? (issue #166)
#   prototype\play.cmd   builds it and starts it
# Left click swings once, right click changes the Mode, and the arrow keys change single values. All keys are on the screen.
# The rules on Sections, Modes and Critical Strikes are as Tom chose them in prototype/weapon-modes (#156), the Lantern as in prototype/staggering (#163).
# Verdict by Tom: a visible blade with a crescent of light, which stops for 0.1 s on contact, and only a Critical Strike cuts through. The side changes only when a swing goes through.
# The impact is "flash, ring and squash" with the sounds "glass and light". The other values stay for comparison.
# Rough stand-ins, because another ticket decides them: the Staff and the Hammer (#159).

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
const FRIEND_DOES := ["none", "beam", "Sword"]
const BOLT_SPEED := 16.0
# How much of a push is left on Enemies with 1, 2 and 3 Sections per side.
const PUSHED_BY := [1.0, 0.6, 0.25]
# The Mode of the Sword, the Staff and the Hammer that make up each of the six Patterns.
# They leave as many cells empty as possible, so that a wrong Mode does not fit.
const OF_EACH := [[0, 0, 2], [2, 1, 1], [1, 0, 0], [0, 2, 0], [2, 0, 3], [0, 3, 2]]

# The spread shows a moment after the hit, so that one sees it run outwards.
const SPREAD_SECONDS := 0.45
const SPREAD_WAITS := 0.1
const SPREAD_COLOUR := Color(0.72, 0.5, 1.0)

const CUE_SECONDS := 0.55
# So much of the Ward must be back before the cue can come again.
const WARD_IS_BACK := 0.6

# Each value one can change: its name, what it can be, and its unit.
const KNOBS := [
	["impact", "Impact", [0, 1, 2, 3], ["none", "sparks", "flash, ring and squash", "sparks, flash and camera kick"]],
	["sounds", "Sounds", [0, 1], ["crack and thump", "glass and light"]],
	["revealed", "Everything is revealed at once", [0, 1], ["no", "yes"]],
]

# A click so much too early still counts.
const CLICK_KEPT := 0.2
# How long the blade stays lit after a swing, and how long the crescent hangs in the air.
const BLADE_STAYS := 0.3
const ARC_FADES := 0.34
const STOPS_FOR := 0.1
const BLADE_LIGHT := 2.5
const BOUNCE_PAUSE := 0.3
const BACK_SECONDS := 0.16
const OUT_SECONDS := 0.12
const HEARD_WITHIN := 12.0
const BLADE_LENGTH := 46.0
# Where the right hand is in each of the four pictures of an attack, from the sword on the left to the right.
const HANDS := [Vector2(14.5, 3), Vector2(14, 7), Vector2(14, 9), Vector2(11, 14)]
# Where the staff is in the same pictures, from end to end, to take it out of them.
const STAFFS := [[39, 8, 36, 41], [43, 22, 32, 42], [43, 26, 29, 43], [43, 33, 21, 43]]

const TREMBLES_BY := 1.5
const TREMBLES_WHEN_REVEALED := 0.75

# The white pulse on an Enemy in the beam: how see-through at its weakest and strongest, and how long one takes.
const PULSE_FROM := 0.05
const PULSE_TO := 0.2
const PULSE_SECONDS := 1.5

const PLATE := Color(0.04, 0.05, 0.08, 0.8)
const HIDDEN := Color(0.15, 0.19, 0.26)
const NOISE := Color(0.5, 0.57, 0.68)
const REVEALED := Color(0.86, 0.95, 1.0)
const FILLED := Color(1.0, 0.72, 0.15)
const SEAM := Color(0.24, 0.29, 0.38)
# Ban Light, from its edge to its middle.
const DEEP := Color(0.29, 0.18, 0.66)
const VIOLET := Color(0.48, 0.34, 0.95)
const PALE := Color(0.70, 0.61, 1.0)
const WHITE := Color(0.95, 0.92, 1.0)
# Round every impact, so that it stands out from an Enemy that the lamp bleaches.
const INK := Color(0.09, 0.04, 0.26)
const FRIEND := Color(0.35, 0.75, 1.0)

const REVEAL_SECONDS := 14.0
const FOCUSED_REVEAL_SECONDS := 2.5
# Left alone for so long, it opens a filled cell every so often, and then its whole Ward comes back.
const ALONE_SECONDS := 25.0
const OPENS_EVERY := 1.5
const WARD_SECONDS := 60.0

# Warm like fire, and the beam a little lighter.
const LAMP_COLOUR := Color(1.0, 0.68, 0.38)
const BEAM_COLOUR := Color(1.0, 0.75, 0.47)
# In degrees to either side, for each value of "The beam shakes".
const SWAY := [0.0, 2.0, 5.0, 9.0]
const JITTER := [0.0, 0.7, 1.5, 2.5]

const SWING_SECONDS := 0.2
# The outline stays so far past the border of a Section.
const BORDER := 8.0

var values := {"slow": 10, "boss": 50, "linger": 1.0, "reach": 9.0, "width": 80.0, "shake": 2, "lamp_reach": 18.0, "lamp_width": 110.0, "core": 1,
	"lit": 50, "impact": 2, "sounds": 1, "revealed": 0}
# For each Weapon.
var stagger_of := [0.25, 0.15, 0.4]
var push_of := [0.3, 0.3, 1.5]
var mode_in := [0, 0, 0]
var weapon := 0
var mode_cache := {}
var bolts: Array[Dictionary] = []
var sparks: Array[Dictionary] = []
# The streak that a Critical Strike leaves as it cuts through.
var cuts: Array[Dictionary] = []
# Where the camera is kicked to, for this player only.
var kick := Vector2.ZERO
var flashes: Array[Dictionary] = []
var bar: Control
# For each sound set, the player of each result.
var impact_sounds: Array[Dictionary] = []
var dull_sound: AudioStreamPlayer2D
var swing_weapon := 0
var swing_mode := 0
var chosen := 0
var cast := 2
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

var swing_wait := 0.0
var swing_side := 1
# Only a swing that goes through makes the next one come from the other side.
var next_side := -1
var swing_hit := []
var click_left := 0.0
# "" at rest, "swing", "stop" in an Enemy, "back" as it Bounces Off, "out" as it is pulled out.
var phase := ""
var phase_left := 0.0
# How far the swing has come, from 0 to 1, and where the Raider aimed. It follows the mouse until the first contact.
var swing_at := 0.0
var swing_aim := 0.0
# The angle of the blade to the aim, and how far it is pulled back.
var blade := 0.0
var pulled := 0.0
var bounced_from := 0.0
var lit_left := 0.0
var lit_for := 0.0
var struck := {}
var arc: ColorRect
var arc_left := 0.0
var blade_light: Node2D
var burst_light: Node2D
var with_staff: SpriteFrames
var with_hilt: SpriteFrames

var friend_at := Vector2.ZERO
var friend_aim := 0.0
var friend_beam: Node2D
var friend_wait := 0.0

var fight := {}
var results: Array[String] = []

# Plays by itself without a window, to check that it works:   PROTOTYPE_AUTOPLAY=1 godot --headless --fixed-fps 60 --path . -- --host
var autoplay := OS.has_environment("PROTOTYPE_AUTOPLAY")
var is_staged := OS.has_environment("PROTOTYPE_PICTURES") or OS.has_environment("PROTOTYPE_CHECK")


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
	var focus := lantern and Input.is_key_pressed(KEY_SHIFT) or bot_focuses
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
	fly(delta)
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
	kick *= exp(-13 * delta)
	var camera := game.get_viewport().get_camera_2d()
	if camera != null:
		camera.offset = kick.round()
	text.visible = help
	text.text = describe()
	show_figure()
	show_arc()


# How far the beam is off from where the Raider aims: a slow, irregular sway and a fast jitter.
func beam_shake() -> float:
	var sway := 0.6 * sin(clock * 3.1) + 0.4 * sin(clock * 7.3 + 1.3)
	return deg_to_rad(sway * SWAY[values.shake] + randf_range(-1, 1) * JITTER[values.shake])


# An Enemy in a beam trembles, as if the Light had it in its grip. Only what one sees of it, not its body.
func vibrate(grid: Dictionary) -> void:
	if not is_instance_valid(grid.enemy):
		return
	var beat := int(clock * 30)
	if grid.get("beat", -1) != beat:
		grid.beat = beat
		grid.trembles = Vector2.from_angle(randf() * TAU) * grid.tremble if grid.alive else Vector2.ZERO
	var figure: Node2D = grid.enemy.get_node("Figure")
	if grid.alive:
		# Flatter the way it is hit, and wider across.
		var is_ahead := absf(cos(grid.get("squash_way", 0.0) - figure.global_rotation)) > 0.7
		figure.scale = Vector2(1 - grid.squash, 1 + grid.squash * 0.7) * KINDS[grid.kind][2] if is_ahead else Vector2(1 + grid.squash * 0.7, 1 - grid.squash) * KINDS[grid.kind][2]
	for part in ["Figure/Body", "Figure/Head"]:
		grid.enemy.get_node(part).position = grid.trembles + grid.jolt.rotated(-grid.enemy.get_node("Figure").global_rotation)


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
	arc = ColorRect.new()
	arc.size = Vector2.ONE * 160
	arc.pivot_offset = arc.size / 2
	arc.mouse_filter = Control.MOUSE_FILTER_IGNORE
	arc.show_behind_parent = true
	arc.material = ShaderMaterial.new()
	arc.material.shader = load("res://prototype/arc_of_light.gdshader")
	over.add_child(arc)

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
	blade_light = make_brief_light(raider, 1.5)
	burst_light = make_brief_light(room, 1.3)
	burst_light.color = PALE
	with_staff = raider.get_node("Figure/UpperBody").sprite_frames
	with_hilt = without_staff(with_staff)
	for sounds in IMPACT_SOUNDS:
		var players := {}
		for did in sounds:
			var player := make_player(room, 0.1, "dull", 0)
			player.stream = make_impact_sound(sounds[did])
			players[did] = player
		impact_sounds.append(players)
	dull_sound = make_player(room, 0.12, "dull", -8)
	for sound in [swoosh, hum]:
		game.add_child(sound)
	apply_room()
	renew()
	if OS.has_environment("PROTOTYPE_CHECK"):
		check()
	elif is_staged:
		stage()


# A Weapon's own kind of Light: it shows and exposes, but Stalkers do not shun it.
func make_brief_light(parent: Node, strength: float) -> Node2D:
	var light: Node2D = raider.get_node("Weapon/Flash").duplicate()
	light.color = VIOLET.lightened(0.15)
	light.energy = strength
	parent.add_child(light)
	return light


func shine(light: Node2D, reach: float, at: Vector2, seconds: float) -> void:
	light.set("ReachInTiles", reach)
	light.texture_scale = 2 * reach * TILE / light.texture.get_width()
	light.global_position = at
	light.ShineFor(seconds)


# The Raider's pictures with the staff and its orbs rubbed out, and a dark hilt in the hand while they hold still or walk.
func without_staff(frames: SpriteFrames) -> SpriteFrames:
	var picture: Image = frames.get_frame_texture("hold", 0).atlas.get_image()
	picture.convert(Image.FORMAT_RGBA8)
	for index in range(7, 21):
		var hand_y := 38
		for y in 48:
			for x in 48:
				var colour := picture.get_pixel(index * 48 + x, y)
				if colour.a == 0:
					continue
				var is_skin := colour.r > 0.75 and colour.g > 0.5
				var is_orb := colour.b - colour.r > 0.09
				# The dark violet rim of an orb.
				# And its white middle, which is a little blue, as no other white is.
				is_orb = is_orb or colour.b - colour.r > 0.02 and colour.r > 0.5 or colour.b > colour.g * 1.5 and colour.b > 0.2 and colour.b > colour.r
				var is_shaft := false
				if index < 17:
					is_shaft = y >= 35 and x >= 14 or y >= 33 and x >= 34
				else:
					var ends: Array = STAFFS[index - 17]
					var spot := Vector2(x, y)
					is_shaft = Geometry2D.get_closest_point_to_segment(spot, Vector2(ends[0], ends[1]), Vector2(ends[2], ends[3])).distance_to(spot) < 3.2
				if is_skin and is_shaft and index < 17:
					hand_y = y
				if is_orb or is_shaft and not is_skin:
					picture.set_pixel(index * 48 + x, y, Color.TRANSPARENT)
		if index < 17:
			# The last row of the hand is known, and the hand is five high.
			draw_hilt(picture, index * 48 + 31, hand_y - 2)
	var texture := ImageTexture.create_from_image(picture)
	var changed: SpriteFrames = frames.duplicate()
	for called in ["hold", "walk", "fire"]:
		for index in changed.get_frame_count(called):
			var part: AtlasTexture = changed.get_frame_texture(called, index).duplicate()
			part.atlas = texture
			changed.set_frame(called, index, part, changed.get_frame_duration(called, index))
	return changed


const RIM := Color(0.09, 0.08, 0.12)
const METAL := Color(0.3, 0.29, 0.36)
const LEATHER := Color(0.2, 0.15, 0.2)

func draw_hilt(picture: Image, x: int, y: int) -> void:
	picture.fill_rect(Rect2i(x - 7, y - 1, 5, 3), RIM)
	picture.fill_rect(Rect2i(x - 6, y, 4, 1), METAL)
	picture.fill_rect(Rect2i(x + 2, y - 5, 4, 11), RIM)
	picture.fill_rect(Rect2i(x + 3, y - 4, 2, 9), METAL)
	# Where the blade comes out.
	picture.fill_rect(Rect2i(x + 6, y - 1, 2, 3), RIM)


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


# Each sound is laid out of: a crack (loudness, seconds until it is gone), a thump (loudness, from and to which pitch, seconds),
# a ring (loudness, seconds, its pitches), and a delay between the pitches of the ring, which makes it run upwards.
const IMPACT_SOUNDS := [
	{
		"bounce": {"long": 0.24, "peak": 0.75, "crack": [0.35, 0.008, 0.15], "thump": [0.9, 190, 95, 0.05], "ring": [0.55, 0.045, [236, 377, 561]]},
		"fill": {"long": 0.24, "peak": 0.8, "crack": [1.0, 0.016, 0.7], "thump": [0.9, 170, 70, 0.06], "ring": [0.16, 0.05, [1480, 2217]]},
		"crit": {"long": 0.5, "peak": 0.97, "crack": [1.2, 0.028, 0.85], "thump": [1.3, 130, 42, 0.14], "ring": [0.35, 0.16, [1318, 1975, 3136]]},
		"release": {"long": 0.5, "peak": 0.9, "crack": [1.1, 0.07, 0.5], "thump": [0.6, 90, 50, 0.1], "ring": [0.45, 0.2, [1975, 2637, 3951]], "delay": 0.025},
	},
	{
		"bounce": {"long": 0.3, "peak": 0.7, "crack": [0.2, 0.006, 0.1], "thump": [0.4, 150, 110, 0.05], "ring": [0.8, 0.075, [311, 466, 698]]},
		"fill": {"long": 0.3, "peak": 0.75, "crack": [0.7, 0.006, 0.9], "thump": [0.6, 200, 90, 0.045], "ring": [0.6, 0.085, [1760, 2637, 3520]]},
		"crit": {"long": 0.7, "peak": 0.97, "crack": [1.0, 0.05, 0.95], "thump": [1.0, 110, 45, 0.12], "ring": [0.8, 0.24, [1318, 1975, 2637, 3951, 5274]]},
		"release": {"long": 0.7, "peak": 0.9, "crack": [0.4, 0.09, 0.95], "thump": [0.3, 100, 60, 0.08], "ring": [0.9, 0.2, [1760, 2217, 2637, 3520, 4434, 5274]], "delay": 0.028},
	},
]

func make_impact_sound(layers: Dictionary) -> AudioStreamWAV:
	var rate := 44100
	var count := int(layers.long * rate)
	var values_of := PackedFloat32Array()
	values_of.resize(count)
	var noise := RandomNumberGenerator.new()
	noise.seed = 7
	var smooth := 0.0
	var turned := 0.0
	var loudest := 0.0
	for at in count:
		var time := at / float(rate)
		var raw := noise.randf_range(-1, 1)
		smooth = lerpf(smooth, raw, layers.crack[2])
		var value: float = smooth * layers.crack[0] * exp(-time / layers.crack[1])
		turned += TAU * lerpf(layers.thump[2], layers.thump[1], exp(-time / 0.03)) / rate
		# A cosine starts at its loudest, so the blow is there from the first sample.
		value += cos(turned) * layers.thump[0] * exp(-time / layers.thump[3])
		for index in layers.ring[2].size():
			var since: float = time - layers.get("delay", 0.0) * index
			if since >= 0:
				value += sin(TAU * layers.ring[2][index] * since) * layers.ring[0] / (1 + 0.5 * index) * exp(-since / layers.ring[1])
		values_of[at] = value * minf(1, (count - at) / 400.0)
		loudest = maxf(loudest, absf(values_of[at]))
	var data := PackedByteArray()
	data.resize(count * 2)
	for at in count:
		data.encode_s16(at * 2, int(values_of[at] / loudest * layers.peak * 32767))
	var sound := AudioStreamWAV.new()
	sound.format = AudioStreamWAV.FORMAT_16_BITS
	sound.mix_rate = rate
	sound.data = data
	return sound


# ---- Enemies

func renew() -> void:
	waiting = -1
	if not is_instance_valid(raider):
		return
	apply_room()
	bolts.clear()
	sparks.clear()
	cuts.clear()
	flashes.clear()
	struck = {}
	phase = ""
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
	fight = {"seconds": 0.0, "attacks": 0, "hits": 0, "crit": 0, "fill": 0, "bounce": 0, "nothing": 0, "friend_hits": 0, "strikes": raider.PrototypeStrikes, "begun": false,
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
		"tremble": 0.0, "white": 0.0, "slow_left": 0.0, "revealed": false, "cue": 0.0, "trembles": Vector2.ZERO, "jolt": Vector2.ZERO,
		"flare": {}, "white_hot": 0.0, "squash": 0.0, "squash_to": 0.0,
		"block": 0, "friend_block": 0, "spread": {}, "stopped": 0.0}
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
	if not mode_cache.has(which):
		mode_cache[which] = make_modes(which)
	return mode_cache[which]


func make_modes(which: int) -> Array:
	match which:
		0:
			return [cells_where(func(x, y): return absi(x - y) <= 1), cells_where(func(x, _y): return x >= 2 and x <= 4),
				cells_where(func(x, y): return absi(x + y - 6) <= 1), cells_where(func(_x, y): return y >= 2 and y <= 4)]
		1:
			var ring := func(x, y): return maxi(absi(x - 3), absi(y - 3))
			return [cells_where(func(x, y): return ring.call(x, y) <= 1), cells_where(func(x, y): return ring.call(x, y) == 2),
				cells_where(func(_x, y): return y == 0 or y == 6), cells_where(func(x, _y): return x == 0 or x == 6)]
	return [cells_where(func(x, y): return x <= 3 and y <= 3), cells_where(func(x, y): return x >= 3 and y <= 3),
		cells_where(func(x, y): return x >= 3 and y >= 3), cells_where(func(x, y): return x <= 3 and y >= 3)]


# Each Pattern is made of one Mode of every Weapon.
func pattern_shape(which: int) -> Array:
	return cells_where(func(x, y): return range(3).any(func(tool): return Vector2i(x, y) in modes_of(tool)[OF_EACH[which][tool]]))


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
		if side == Vector2.ZERO:
			continue
		# The old one stays until they are clearly on the side of another.
		var off := absf(angle_difference(angle, side.angle())) - (deg_to_rad(2 * BORDER) if block == old else 0.0)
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
	return {"covers": covers, "fills": open_cells(grid, block, covers).keys()}


# While any of the Ward is left, nothing can be filled.
func is_warded(grid: Dictionary) -> bool:
	return grid.reveal < grid.full_at


# Those of the cells that an attack can fill: the open ones of a Pattern, once the whole grid is revealed.
func open_cells(grid: Dictionary, block: int, covers: Dictionary) -> Dictionary:
	var open := {}
	if is_warded(grid):
		return open
	for pattern in grid.patterns:
		if pattern.block == block and not pattern.complete:
			for cell in pattern.cells:
				if covers.has(cell) and not grid.done.has(cell):
					open[cell] = true
	return open


# The full shape lies on Patterns, and at least one cell is new.
func is_critical(grid: Dictionary, block: int, result: Dictionary) -> bool:
	return not result.fills.is_empty() and result.covers.keys().all(func(cell):
		return grid.patterns.any(func(pattern): return pattern.block == block and cell in pattern.cells))


func best_mode(grid: Dictionary, block: int, which: int) -> int:
	var best := 0
	var most := -1
	for mode in modes_of(which).size():
		var result := judge(grid, block, which, mode)
		var filled: int = result.fills.size()
		if is_critical(grid, block, result):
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
	for timers in [grid.flash, grid.spread, grid.flare]:
		for cell in timers.keys():
			timers[cell] -= delta
			if timers[cell] <= 0:
				timers.erase(cell)
	grid.jolt = grid.jolt.move_toward(Vector2.ZERO, delta * 60)
	# It stays squashed while the sword is stuck in it, and then springs back.
	if phase != "stop" or struck.is_empty() or struck.grid != grid:
		grid.squash_to = move_toward(grid.squash_to, 0.0, delta * 3)
	grid.squash = lerpf(grid.squash, grid.squash_to, 1 - exp(-25 * delta))
	grid.white_hot = maxf(0, grid.white_hot - delta)
	if not grid.alive:
		# One still sees the last cells fill.
		grid.shown = move_toward(grid.shown, 0.0, delta * 1.6)
		return
	var enemy: Node2D = grid.enemy
	var seen: bool = game.PrototypeSees(raider, enemy)
	var beams := [focused, friend_beam].filter(func(light): return is_on(light, enemy)).size()
	# Only lasting Light Weakens it, not that of a Weapon.
	var is_lit: bool = game.PrototypeIsInLight(enemy.global_position)
	grid.held = beams > 0
	grid.shown = move_toward(grid.shown, 1.0 if seen else 0.0, delta * 5)
	grip(grid, is_lit, delta)
	grid.stopped = maxf(0, grid.stopped - delta)
	var is_after_nobody: bool = enemy.State == "wandering" or enemy.State == "Searching"
	grid.alone = grid.alone + delta if is_after_nobody and not is_lit and not grid.held else 0.0
	if values.revealed == 1:
		grid.reveal = 1.0
	elif grid.held:
		grid.reveal = minf(1, grid.reveal + beams * delta / FOCUSED_REVEAL_SECONDS)
	elif is_lit:
		grid.reveal = minf(1, grid.reveal + delta / REVEAL_SECONDS)
	elif grid.alone > ALONE_SECONDS:
		regenerate(grid, delta)
	watch_reveal(grid)


# First its filled cells open again, then its Ward comes back. Finished Sections stay filled.
func regenerate(grid: Dictionary, delta: float) -> void:
	var filled: Array = grid.done.keys().filter(func(cell): return is_unfinished(grid, cell.y / BLOCK * grid.blocks + cell.x / BLOCK))
	if filled.is_empty():
		grid.reveal = maxf(0, grid.reveal - delta / WARD_SECONDS)
		return
	grid.alone -= OPENS_EVERY
	grid.done.erase(filled.back())
	for pattern in grid.patterns:
		pattern.complete = pattern.cells.all(func(cell): return grid.done.has(cell))


# ---- what Light does to it, and the cue once all is revealed

func grip(grid: Dictionary, is_lit: bool, delta: float) -> void:
	# It stays slow a little longer than the beam, while the trembling and the pulse fade out.
	grid.slow_left = values.linger if grid.held else maxf(0, grid.slow_left - delta)
	var is_slow: bool = grid.held or grid.slow_left > 0
	var fades: float = 1.0 if grid.held else grid.slow_left / maxf(0.01, values.linger)
	# Only how fast it moves. It growls and lunges as fast as ever, but starts no Strike in the beam or right after it.
	var speed: float = (values.boss if grid.kind == "Boss" else values.slow) / 100.0 if is_slow else 1.0
	grid.enemy.PrototypeSpeed = minf(speed, values.lit / 100.0) if is_lit else speed
	grid.enemy.PrototypeIsHeld = is_slow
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

# What it did: "bounce", "nothing", "fill" or "crit". The force of a Critical Strike comes with land(), once the sword cuts through.
# What it did: "bounce", "nothing", "fill" or "crit". The force of a Critical Strike comes with land(), once the sword cuts through.
# Along is the way in which the attack moves, and spot where it touches the Enemy.
func hit(grid: Dictionary, which: int, mode: int, spot: Vector2, along: float, mine: bool) -> String:
	var block: int = grid.block if mine else grid.friend_block
	var result := judge(grid, block, which, mode)
	var did := "bounce" if is_warded(grid) else "nothing" if result.fills.is_empty() else "crit" if is_critical(grid, block, result) else "fill"
	fight["hits" if mine else "friend_hits"] += 1
	if mine:
		fight[did] += 1
	grid.alone = 0.0
	match did:
		"bounce":
			for cell in result.covers:
				grid.flare[cell] = FLARE_SECONDS
		"nothing":
			play_at(dull_sound, spot)
		_:
			fill(grid, block, result.fills, false)
	if did == "crit":
		spread(grid, block, result.covers)
		grid.enemy.PrototypeFlinch(raider, stagger_of[which] + STOPS_FOR)
		grid.stopped = stagger_of[which] + STOPS_FOR
	else:
		grid.enemy.PrototypeShrugOff(raider)
	if did != "nothing":
		strike_home(grid, did, spot, along)
	return did


# The sword cuts through: only now it jerks back, in a burst of light. The stronger it is, the less far.
func land(grid: Dictionary, which: int, from: Vector2, spot: Vector2, along: float) -> void:
	grid.enemy.PrototypeFlinch(raider, stagger_of[which])
	grid.enemy.PrototypePush(from.direction_to(grid.enemy.position) * push_of[which] * TILE * PUSHED_BY[grid.blocks - 1])
	strike_home(grid, "release", spot, along)


# ---- the impact: this is what the second round is about

# For each result: sparks, their speed, how far the flash and the ring reach, the squash, and the camera kick in pixels.
# "release" is the second beat of a Critical Strike, as the sword cuts through.
const FORCES := {
	"bounce": {"sparks": 10, "speed": 260.0, "flash": 0, "ring": 21, "squash": 0.0, "kick": -3.0, "seconds": 0.18},
	"fill": {"sparks": 14, "speed": 420.0, "flash": 15, "ring": 17, "squash": 0.16, "kick": 3.0, "seconds": 0.16},
	"crit": {"sparks": 24, "speed": 560.0, "flash": 27, "ring": 27, "squash": 0.34, "kick": 6.0, "seconds": 0.2},
	"release": {"sparks": 34, "speed": 700.0, "flash": 0, "ring": 42, "squash": -0.22, "kick": 9.0, "seconds": 0.26},
}
const FLARE_SECONDS := 0.4

# What one sees and hears of an attack that hits, all of it from the very moment of the contact.
func strike_home(grid: Dictionary, did: String, spot: Vector2, along: float) -> void:
	play_at(impact_sounds[values.sounds][did], spot)
	if values.impact == 0:
		return
	var force: Dictionary = FORCES[did]
	var way := Vector2.from_angle(along)
	var off: Vector2 = grid.enemy.position.direction_to(spot)
	var has_sparks: bool = values.impact != 2
	var has_flash: bool = values.impact != 1
	if has_sparks:
		# A shield throws them back, a cut takes them along.
		var towards: Vector2 = off * 1.2 - way * 0.6 if did == "bounce" else way + off * 0.5 if did != "release" else way
		for index in force.sparks:
			var life := randf_range(0.1, 0.32)
			sparks.append({"at": spot if did != "release" else grid.enemy.position + way * randf_range(-12, 12), "left": life, "life": life, "dull": did == "bounce",
				"goes": towards.normalized().rotated(randfn(0, 0.7 if did == "bounce" else 0.55)) * force.speed * randf_range(0.25, 1.0), "big": randf() < 0.45})
	if has_flash:
		flashes.append({"at": spot if did in ["bounce", "fill"] else grid.enemy.position.lerp(spot, 0.5), "did": did, "arm": force.flash, "left": force.seconds, "seconds": force.seconds,
			"ring": force.ring if values.impact == 2 or did == "bounce" else 0, "turned": (spot - raider.position).angle(), "faces": off.angle(), "enemy": grid.enemy})
	if did == "release":
		cuts.append({"at": grid.enemy.position, "angle": along, "left": CUT_SECONDS})
	if values.impact == 2 and did != "bounce":
		grid.squash_to = force.squash
		grid.squash = force.squash
		grid.squash_way = off.angle()
	if did != "bounce":
		grid.jolt = -off * {"fill": 5, "crit": 4, "release": 7}[did]
	if has_flash:
		grid.white_hot = {"bounce": 0.0, "fill": 0.05, "crit": STOPS_FOR, "release": 0.05}[did]
	if values.impact == 3:
		kick = way * force.kick
	if did == "release":
		shine(burst_light, BLADE_LIGHT + 1, spot, 0.1)


const CUT_SECONDS := 0.2

func fly(delta: float) -> void:
	for spark in sparks:
		spark.left -= delta
		spark.at += spark.goes * delta
		spark.goes *= 1 - 9 * delta
	sparks = sparks.filter(func(spark): return spark.left > 0)
	for cut in cuts:
		cut.left -= delta
	cuts = cuts.filter(func(cut): return cut.left > 0)
	for flash in flashes:
		flash.left -= delta
	flashes = flashes.filter(func(flash): return flash.left > 0)


func fill(grid: Dictionary, block: int, cells: Array, is_spread: bool) -> void:
	for index in cells.size():
		var cell: Vector2i = cells[index]
		grid.done[cell] = true
		if is_spread:
			grid.spread[cell] = SPREAD_SECONDS
		else:
			grid.flash[cell] = 0.3
	for pattern in grid.patterns:
		if not pattern.complete and pattern.block == block and pattern.cells.all(func(cell): return grid.done.has(cell)):
			pattern.complete = true
			for cell in pattern.cells:
				grid.flash[cell] = 0.5


func die_if_filled(grid: Dictionary) -> void:
	if grid.alive and grid.patterns.all(func(pattern): return pattern.complete):
		die(grid)


# A Critical Strike also fills cells near by. That is no hit of its own: it has no impact and never spreads on.
func spread(grid: Dictionary, block: int, covers: Dictionary) -> void:
	var around := {}
	for cell in covers:
		for x in [-1, 0, 1]:
			for y in [-1, 0, 1]:
				around[cell + Vector2i(x, y)] = true
	fill(grid, block, open_cells(grid, block, around).keys(), true)


func play_at(sound: AudioStreamPlayer2D, at: Vector2) -> void:
	sound.position = at
	sound.pitch_scale = randf_range(0.93, 1.07)
	sound.play()


func die(grid: Dictionary) -> void:
	grid.alive = false
	grid.enemy.PrototypeDie()
	if grids.all(func(other): return not other.alive):
		var strikes: int = raider.PrototypeStrikes - fight.strikes
		var used := " and ".join(fight.used.keys())
		if friend_does > 0:
			used += " with a friend (%s)" % FRIEND_DOES[friend_does]
		results.push_front("%s, %s: %.0f s, %d hits, %d Critical, %d Bounced Off, %d Strikes" % ["+".join(CASTS[cast]), used,
			fight.seconds, fight.hits, fight.crit, fight.bounce, strikes])
		results.resize(mini(results.size(), 3))
		if autoplay:
			tally.append([fight.seconds, fight.hits, fight.crit, fight.fill, fight.bounce, fight.nothing, strikes, 100 * fight.stopped / maxf(0.1, fight.lived)])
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


# ---- the sword: this is what the prototype is about

func swing(delta: float, focus: bool) -> void:
	swing_wait -= delta
	click_left -= delta
	if bot_fires or not autoplay and Input.is_action_just_pressed("fire"):
		click_left = CLICK_KEPT
		bot_fires = false
	if focus or raider.IsDowned or game.IsMenuOpen:
		click_left = 0
	if click_left > 0 and swing_wait <= 0 and phase == "":
		attack()
	if swing_hit.is_empty() or phase == "":
		swing_aim = raider.Aim
	phase_left -= delta
	match phase:
		"swing": move_on(delta)
		"stop":
			if phase_left <= 0:
				let_go()
		"back":
			# Fast at first, as from a blow.
			var share := clampf(1 - phase_left / BACK_SECONDS, 0, 1)
			blade = bounced_from - swing_side * 0.9 * (1 - pow(1 - share, 3))
			pulled = 8 * sin(PI * share)
			if phase_left <= 0:
				come_to_rest()
		"out":
			pulled = 16 * sin(PI * clampf(1 - phase_left / OUT_SECONDS, 0, 1))
			if phase_left <= 0:
				come_to_rest()
		_:
			pulled = move_toward(pulled, 0, delta * 100)
			lit_left -= delta
			# To where the next swing begins.
			blade = move_toward(blade, -width() / 2 * next_side, delta * 9)
	if is_lit_now():
		lit_for += delta
		var spot: Vector2 = raider.position + Vector2.from_angle(swing_aim + blade) * 34
		shine(blade_light, BLADE_LIGHT, spot if game.PrototypeIsClear(raider.position, spot) else raider.position, 0.03)
	else:
		lit_for = 0.0
	arc_left = maxf(0, arc_left - delta / ARC_FADES) if phase in ["", "back", "out"] else 1.0


func attack() -> void:
	click_left = 0
	if autoplay:
		bot_choose()
	var kind: Dictionary = WEAPONS[weapon]
	swing_wait = kind.every
	swing_weapon = weapon
	swing_mode = mode_now()
	fight.attacks += 1
	fight.used[kind.name] = true
	raider.PrototypeMakeNoise(HEARD_WITHIN)
	swoosh.pitch_scale = randf_range(0.9, 1.15) * kind.pitch
	swoosh.play()
	if kind.arc == 0:
		raider.get_node("Figure").ShowFiring()
		shoot(raider.position, raider.Aim, weapon, swing_mode, true)
		return
	swing_side = next_side
	swing_at = 0.0
	swing_hit = []
	struck = {}
	pulled = 0.0
	phase = "swing"
	blade = -width() / 2 * swing_side


func width() -> float:
	return deg_to_rad(WEAPONS[swing_weapon].arc)


func is_lit_now() -> bool:
	return phase != "" or lit_left > 0


func move_on(delta: float) -> void:
	var to := minf(1, swing_at + delta / SWING_SECONDS)
	var next := first_in_way(to)
	swing_at = to if next.is_empty() else next.at
	blade = (swing_at - 0.5) * width() * swing_side
	if not next.is_empty():
		touch(next.grid)
	elif swing_at >= 1:
		next_side = -swing_side
		come_to_rest()


# The first Enemy that the sword meets up to there. Whoever is behind a wall is safe.
func first_in_way(to: float) -> Dictionary:
	var first := {}
	for grid in grids:
		var to_enemy: Vector2 = grid.enemy.global_position - raider.global_position
		var size: float = KINDS[grid.kind][2]
		if not grid.alive or grid in swing_hit or to_enemy.length() > WEAPONS[swing_weapon].reach * TILE + 14 * (size - 1):
			continue
		var along := angle_difference(swing_aim, to_enemy.angle()) * swing_side + width() / 2
		# It meets the side of its body, not only the middle, and sinks in a little.
		var enters := along - 0.55 * asin(minf(1, 14 * size / maxf(1, to_enemy.length())))
		if along < -0.15 or along > width() + 0.15 or not game.PrototypeIsClear(raider.global_position, grid.enemy.global_position):
			continue
		var at := maxf(swing_at, enters / width())
		if at <= to and (first.is_empty() or at < first.at):
			first = {"grid": grid, "at": at}
	return first


func touch(grid: Dictionary) -> void:
	swing_hit.append(grid)
	# All else falls silent for the blow.
	swoosh.stop()
	var did := hit(grid, swing_weapon, swing_mode, contact_spot(grid), sword_moves(), true)
	struck = {"grid": grid, "did": did}
	if did == "bounce":
		phase = "back"
		phase_left = BACK_SECONDS
		bounced_from = blade
		swing_wait += BOUNCE_PAUSE
		raider.PrototypeJerk(grid.enemy.position.direction_to(raider.position) * 7)
		return
	phase = "stop"
	phase_left = STOPS_FOR
	if STOPS_FOR == 0:
		let_go()


func sword_moves() -> float:
	return swing_aim + blade + PI / 2 * swing_side


# On the blade, where it is in the side of the Enemy.
func contact_spot(grid: Dictionary) -> Vector2:
	return raider.position + Vector2.from_angle(swing_aim + blade) * clampf(raider.position.distance_to(grid.enemy.position) - 6, 18, 54)


func let_go() -> void:
	var grid: Dictionary = struck.grid
	phase = "out"
	phase_left = OUT_SECONDS
	if struck.did == "crit":
		if grid.alive:
			land(grid, swing_weapon, raider.position, contact_spot(grid), sword_moves())
		phase = "swing"
	die_if_filled(grid)


func come_to_rest() -> void:
	phase = ""
	lit_left = BLADE_STAYS


func shoot(from: Vector2, aim: float, which: int, mode: int, mine: bool) -> void:
	bolts.append({"from": from, "at": from, "aim": aim, "left": 12 * TILE, "weapon": which, "mode": mode, "mine": mine})


func move_bolts(delta: float) -> void:
	for bolt in bolts.duplicate():
		var next: Vector2 = bolt.at + Vector2.from_angle(bolt.aim) * BOLT_SPEED * TILE * delta
		bolt.left -= BOLT_SPEED * TILE * delta
		var met := grids.filter(func(grid):
			return grid.alive and Geometry2D.get_closest_point_to_segment(grid.enemy.position, bolt.at, next).distance_to(grid.enemy.position) < 15 * KINDS[grid.kind][2])
		if not met.is_empty():
			if hit(met[0], bolt.weapon, bolt.mode, bolt.at, bolt.aim, bolt.mine) == "crit":
				land(met[0], bolt.weapon, bolt.from, bolt.at, bolt.aim)
			die_if_filled(met[0])
		if not met.is_empty() or bolt.left <= 0 or not game.PrototypeIsClear(bolt.at, next):
			bolts.erase(bolt)
		bolt.at = next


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

# Which picture of the Raider fits to where the sword is.
func show_figure() -> void:
	var body: AnimatedSprite2D = raider.get_node("Figure/UpperBody")
	var frames := with_staff if weapon == 1 else with_hilt
	if body.sprite_frames != frames:
		body.sprite_frames = frames
		body.play("hold")
	if weapon == 1:
		return
	if is_lit_now() and not raider.IsDowned:
		if body.animation != "fire" or body.is_playing():
			body.play("fire")
			body.pause()
		body.frame = hand_now()
	elif body.animation == "fire":
		body.play("hold")


func hand_now() -> int:
	return clampi(int((blade / width() + 0.5) * 4), 0, 3)


func show_arc() -> void:
	arc.visible = arc_left > 0 and swing_weapon != 1
	if phase != "":
		# It goes along with the Raider during the swing, and then hangs where it is.
		arc.position = raider.get_node("Figure").global_position - arc.size / 2
		arc.rotation = swing_aim
	var uniforms := {"start": -width() / 2 * swing_side, "span": width(), "now": swing_at * width(), "side": float(swing_side),
		"reach": WEAPONS[swing_weapon].reach * TILE - 2, "left": arc_left}
	for one in uniforms:
		arc.material.set_shader_parameter(one, uniforms[one])


func draw_over() -> void:
	for grid in grids:
		if not is_instance_valid(grid.enemy):
			continue
		if grid.alive and grid.white > 0 and grid.shown > 0:
			draw_grip(grid)
		if grid.white_hot > 0:
			var body: Polygon2D = grid.enemy.get_node("Figure/Body")
			over.draw_set_transform_matrix(body.global_transform)
			over.draw_colored_polygon(body.polygon, WHITE)
			over.draw_polyline(body.polygon + PackedVector2Array([body.polygon[0]]), INK, 2)
			over.draw_set_transform_matrix(Transform2D.IDENTITY)
	if is_lit_now():
		draw_blade()
	for cut in cuts:
		draw_cut(cut)
	for flash in flashes:
		draw_flash(flash)
	for spark in sparks:
		draw_spark(spark, true)
	for spark in sparks:
		draw_spark(spark, false)
	if friend_does > 0:
		over.draw_circle(friend_at, 9, FRIEND)
		over.draw_line(friend_at, friend_at + Vector2.from_angle(friend_aim) * 14, FRIEND, 3)
	for bolt in bolts:
		var back: Vector2 = Vector2.from_angle(bolt.aim) * 5
		for step in 4:
			over.draw_rect(Rect2((bolt.at - back * step).snapped(Vector2.ONE * 2) - Vector2.ONE * (4 - step), Vector2.ONE * 2 * (4 - step)),
				Color((PALE if bolt.mine else FRIEND).lightened(0.6 - 0.15 * step), 1 - 0.2 * step))


# Drawn facing right and turned as a whole, as all characters are.
func draw_blade() -> void:
	var middle: Vector2 = raider.get_node("Figure").global_position
	var hand: Vector2 = middle + HANDS[hand_now()].rotated(raider.ShownAim)
	var tip := middle + Vector2.from_angle(swing_aim + blade) * 62
	over.draw_set_transform(hand, hand.angle_to_point(tip))
	var back := -roundf(pulled)
	over.draw_rect(Rect2(back - 7, -1, 9, 3), RIM)
	over.draw_rect(Rect2(back - 6, 0, 8, 1), LEATHER)
	over.draw_rect(Rect2(back + 2, -5, 4, 11), RIM)
	over.draw_rect(Rect2(back + 3, -4, 2, 9), METAL)
	# It flares up and goes out from its tip.
	var grown := minf(minf(1, lit_for / 0.05), 1.0 if phase != "" else clampf(lit_left / 0.1, 0, 1))
	var from := back + 6
	var length := roundf(BLADE_LENGTH * grown)
	if swing_weapon == 2:
		over.draw_rect(Rect2(from, -1, length - 14, 3), LEATHER)
		for ring in [[0, DEEP], [1, VIOLET], [3, PALE], [5, WHITE]]:
			if length > 24:
				over.draw_rect(Rect2(from + length - 18 + ring[0], -11 + ring[0], 17 - 2 * ring[0], 23 - 2 * ring[0]), ring[1])
	else:
		# A dark rim, or it would melt into the crescent behind it.
		for row in [[3, INK, 0.8], [2, VIOLET, 1.0], [1, PALE, 1.0], [0, WHITE, 1.0]]:
			# Each row ends a little earlier than the one inside it, which makes the tip.
			over.draw_rect(Rect2(from, -row[0], maxf(0, length - 3 * row[0]), 2 * row[0] + 1), Color(row[1], row[2]))
	over.draw_set_transform_matrix(Transform2D.IDENTITY)


# A streak of whole pixels the way it flies, the faster the longer. First the dark rims of all, then their bright middles.
func draw_spark(spark: Dictionary, is_rim: bool) -> void:
	var share: float = spark.left / spark.life
	var size := 2 if spark.big and share > 0.4 else 1
	var colour := VIOLET if spark.dull and share < 0.7 else WHITE if share > 0.5 else PALE if share > 0.25 else VIOLET
	var way: Vector2 = spark.goes.normalized()
	for step in clampi(int(spark.goes.length() / 32), 1, 13):
		var at: Vector2 = (spark.at - way * step).floor()
		if is_rim:
			over.draw_rect(Rect2(at - Vector2.ONE, Vector2.ONE * (size + 2)), INK if spark.big else DEEP)
		else:
			over.draw_rect(Rect2(at, Vector2.ONE * size), colour)


# A star at the contact and, if it has one, a ring that runs outwards. On a Ward the ring is the side of a shield.
func draw_flash(flash: Dictionary) -> void:
	var share: float = flash.left / flash.seconds
	var at: Vector2 = flash.at.floor()
	if flash.ring > 0:
		var is_shield: bool = flash.did == "bounce"
		var middle: Vector2 = flash.enemy.global_position.floor() if is_shield and is_instance_valid(flash.enemy) else at
		var radius: float = flash.ring if is_shield else lerpf(5, flash.ring, 1 - share * share)
		var half := 0.95 if is_shield else PI
		var thick := 3 if share > 0.6 else 2 if share > 0.3 else 1
		var steps := int(2 * half * radius)
		for ring in [[radius - 1, thick + 2, INK], [radius, thick, VIOLET if is_shield and share < 0.75 else WHITE if share > 0.45 else PALE]]:
			for step in steps + 1:
				var spot: Vector2 = middle + Vector2.from_angle(flash.faces - half + 2 * half * step / steps) * (radius + 0.0)
				over.draw_rect(Rect2(spot.floor() - Vector2.ONE * (ring[1] / 2), Vector2.ONE * ring[1]), ring[2])
	if flash.arm == 0:
		return
	# Full while the sword is stuck, then it closes. One long ray lies across the blade, so that it looks like a blow.
	var arm: float = flash.arm * minf(1, share * 2)
	for ring in [[2, INK], [0, VIOLET], [-3, PALE], [-6, WHITE]]:
		if flash.did == "crit":
			draw_star(at, flash.turned + PI / 4, arm * 0.62 + ring[0], arm * 0.62 + ring[0], 3.0 + ring[0] * 0.5, ring[1])
	for ring in [[2, INK], [0, VIOLET], [-3, PALE], [-6, WHITE]]:
		draw_star(at, flash.turned, arm * 0.6 + ring[0], arm + ring[0], arm * 0.22 + 1 + ring[0] * 0.5, ring[1])
	over.draw_set_transform_matrix(Transform2D.IDENTITY)


# Four rays that run out into a point, in whole art pixels, turned as a whole.
func draw_star(at: Vector2, turned: float, ahead: float, across: float, thick: float, colour: Color) -> void:
	over.draw_set_transform(at, turned)
	for step in int(maxf(ahead, across)) + 1:
		for ray in [[ahead, true], [across, false]]:
			if step > ray[0] or thick <= 0:
				continue
			var half := roundf(thick * pow(1 - step / maxf(1, ray[0]), 1.6))
			for side in [-1, 1]:
				if ray[1]:
					over.draw_rect(Rect2(step * side, -half, 1, 2 * half + 1), colour)
				else:
					over.draw_rect(Rect2(-half, step * side, 2 * half + 1, 1), colour)


# A streak right through the Enemy, the way the sword went.
func draw_cut(cut: Dictionary) -> void:
	var share: float = cut.left / CUT_SECONDS
	over.draw_set_transform(cut.at, cut.angle)
	for ring in [[5, INK], [4, VIOLET], [2, PALE], [1, WHITE]]:
		var half := roundf(ring[0] * share)
		var long := roundf(34 - 4 * ring[0])
		over.draw_rect(Rect2(-long + roundf(30 * (1 - share)), -half, 2 * long, 2 * half + 1), ring[1])
	over.draw_set_transform_matrix(Transform2D.IDENTITY)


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
		if grid.shown <= 0 or not is_instance_valid(grid.enemy):
			continue
		var cell: float = [5, 4, 4][grid.blocks - 1]
		var body: Vector2 = view.get_canvas_transform() * grid.enemy.get_node("Figure").global_position / zoom
		var radius: float = 14 * KINDS[grid.kind][2] + 4
		# Below the Enemy while the Raider is right above it, or the grid would hide them in a close fight.
		var to_raider: Vector2 = raider.position - grid.enemy.position
		var is_in_the_way: bool = to_raider.y < 0 and to_raider.y > -5 * TILE and absf(to_raider.x) < 1.8 * TILE
		grid.side = move_toward(grid.get("side", -1.0), 1.0 if is_in_the_way else -1.0, 0.15)
		grid.outlined = 0.0 if grid != target or not grid.alive else 1.0 if is_in_reach(grid) else 0.55
		draw_grid(grid, body + Vector2(0, grid.side * (radius + 4 + grid.size * cell / 2)), cell)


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
		if grid.flare.has(spot):
			colour = colour.lerp(WHITE if grid.flare[spot] > FLARE_SECONDS * 0.8 else VIOLET, minf(1, grid.flare[spot] / FLARE_SECONDS * 1.6))
			colour.a = 1.0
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
	for spot in result.covers if is_critical(grid, grid.block, result) else {}:
		var fits: bool = spot in result.fills
		# Filled cells must go on looking filled.
		if not grid.flash.has(spot) and not grid.spread.has(spot):
			overlay.draw_rect(Rect2(corner + Vector2(spot) * cell, Vector2.ONE * (cell - gap)),
				Color(PALE if fits else VIOLET, (0.85 if fits else 0.2 if grid.done.has(spot) else 0.55) * alpha))
	overlay.draw_rect(Rect2(corner + Vector2(corner_of(grid, grid.block)) * cell - Vector2.ONE, Vector2.ONE * (BLOCK * cell + 2 - gap)),
		Color(PALE, alpha), false, 2.0)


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
	values[knob[0]] = knob[2][clampi(knob[2].find(values[knob[0]]) + by, 0, knob[2].size() - 1)]


func describe() -> String:
	var lines := ["Right click: next Mode   (also wheel, 1 to 4)", "Left click: swing once", "Hold Shift: focus the beam",
		"C: Enemies (%s)   X: start over" % " + ".join(CASTS[cast]), "B: friend (%s)" % FRIEND_DOES[friend_does],
		"Q: lamp %s   L: room light %s   H: hide this" % ["on" if lantern else "off", "on" if room_light else "off"], "", "Arrow keys: choose and change"]
	for index in KNOBS.size():
		var knob: Array = KNOBS[index]
		var value = values[knob[0]]
		var reads: String = knob[3][knob[2].find(value)] if knob[3] is Array else str(value).trim_suffix(".0") + knob[3]
		lines.append("%s %s: %s" % [">" if index == chosen else "   ", knob[1], reads])
	lines.append_array(["", "Now: %d Critical, %d filled, %d Bounced Off, %d nothing to fill, %d Strikes taken" % [fight.crit, fight.fill, fight.bounce, fight.nothing, raider.PrototypeStrikes - fight.strikes]])
	if not results.is_empty():
		lines.append("Last fights:")
		lines.append_array(results)
	return "\n".join(lines)


# ---- playing by itself

var bot_focuses := false
var bot_fires := false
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
	bot_fires = swing_wait <= 0 and phase == "" and (not bot_focuses and clear and (away < minf(reach + 0.3, 7) and (ready or away < 2.3) or enemy.State == "lunging"))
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
				for friend in [0] if OS.has_environment("PROTOTYPE_ALONE") else [0, 2]:
					plans.append([which.to_int(), tool, chooses, friend])
	var rounds := 4
	if bot_plan == 0:
		# Such as PROTOTYPE_SET=look=2,stop=0.25
		for one in OS.get_environment("PROTOTYPE_SET").split(",", false):
			values[one.get_slice("=", 0)] = one.get_slice("=", 1).to_float() if "." in one else one.get_slice("=", 1).to_int()
	if bot_plan > 0 and bot_plan % rounds == 0:
		var plan: Array = plans[bot_plan / rounds - 1]
		var sums := [0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0]
		for one in tally:
			for index in 8:
				sums[index] += float(one[index]) / tally.size()
		print("RESULT %-16s %-7s %-7s friend %-8s | %5.1f s, %5.1f hits: %4.1f Critical, %4.1f filled, %4.1f Bounced Off, %4.1f nothing; %4.1f Strikes, stopped %3.0f%%, too long %d of %d" % (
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


# Poses each moment that has to look right and saves one sheet per Impact into the folder that the environment variable names.
# From left to right: mid-swing, Bounces Off, fills, Critical Strike and its release, each on the first picture and 3 ticks later.
# Above with the Lantern, below without it.
const SHOT := Vector2i(340, 340)

func stage() -> void:
	help = false
	raider.position = Vector2(560, 420)
	raider.PrototypeAim = -0.35
	cast = 1
	for style in 4:
		values.impact = style
		var sheet := Image.create(SHOT.x * 9, SHOT.y * 2, false, Image.FORMAT_RGBA8)
		for row in 2:
			lantern = row == 0
			var column := 0
			for one in [["", "swing", 0], ["bounce", "back", 1], ["fill", "stop", 1], ["crit", "stop", 1], ["crit", "swing", 1]]:
				await pose(one[0])
				bot_fires = true
				if one[0] == "":
					await until(func(): return phase == "swing")
					await until(func(): return swing_at > 0.6)
				else:
					await until(func(): return not struck.is_empty() and phase == one[1])
				await shoot_picture(sheet, Vector2i(column, row))
				column += 1
				if one[2] == 1:
					await pause(0.05)
					await shoot_picture(sheet, Vector2i(column, row))
					column += 1
				print("SHOT impact %d, lantern %s, wants '%s' %s: did '%s'" % [style, lantern, one[0], one[1], struck.get("did", "")])
				await until(func(): return not is_lit_now())
		sheet.save_png("%s/impact-%d.png" % [OS.get_environment("PROTOTYPE_PICTURES"), style])
	get_tree().quit()


func shoot_picture(sheet: Image, place: Vector2i) -> void:
	await RenderingServer.frame_post_draw
	var picture := get_viewport().get_texture().get_image()
	picture.convert(Image.FORMAT_RGBA8)
	var middle := Vector2i(get_viewport().get_screen_transform() * get_viewport().get_canvas_transform() * (raider.position + Vector2(24, -26)))
	sheet.blit_rect(picture, Rect2i(middle - SHOT / 2, SHOT), place * SHOT)


# An Enemy that stands still in front of the Raider, in the state that leads to what is wanted.
func pose(wants: String, is_pair := false, side := -1) -> void:
	renew()
	var grid: Dictionary = grids[0]
	grid.enemy.set_physics_process(false)
	grid.enemy.position = raider.position + (Vector2.from_angle(raider.PrototypeAim) * (46 if wants != "" else 400))
	grid.enemy.rotation = PI
	grid.enemy.get_node("Figure").ShowAt(grid.enemy.position, PI)
	grid.shown = 1.0
	grid.reveal = 0.5 if wants == "bounce" else 1.0
	if is_pair:
		add_enemy("Strong", raider.position + Vector2.from_angle(raider.PrototypeAim + 0.7 * side) * 50)
		grids[1].enemy.set_physics_process(false)
		grids[1].shown = 1.0
		grids[1].reveal = grid.reveal
	swing_wait = 0
	next_side = side
	await pause(0.7)
	for mode in modes_of(0).size():
		mode_in[0] = mode
		var result := judge(grid, 0, 0, mode)
		if wants == "bounce" or is_critical(grid, 0, result) == (wants == "crit") and not result.fills.is_empty():
			return


func until(is_so: Callable) -> void:
	while not is_so.call():
		await get_tree().physics_frame


func pause(seconds: float) -> void:
	var end := clock + seconds
	await until(func(): return clock >= end)


# Tries the rules that no picture shows, without a window:   PROTOTYPE_CHECK=1 godot --headless --fixed-fps 60 --path . -- --host
func check() -> void:
	raider.position = Vector2(560, 420)
	raider.PrototypeAim = 0.0
	cast = 1
	await pose("")
	Input.action_press("fire")
	await pause(2.0)
	Input.action_release("fire")
	tell("holding for 2 s swings once", fight.attacks == 1, fight.attacks)
	for early in [0.12, 0.3]:
		await pose("")
		Input.action_press("fire")
		await pause(0.05)
		Input.action_release("fire")
		await until(func(): return swing_wait <= early)
		Input.action_press("fire")
		await pause(0.05)
		Input.action_release("fire")
		await pause(0.8)
		tell("a click %.2f s too early %s" % [early, "counts" if early < CLICK_KEPT else "is lost"], fight.attacks == (2 if early < CLICK_KEPT else 1), fight.attacks)
	# After each kind of swing: how often it hits, and whether the next one comes from the other side.
	for one in [["", false, 0, true], ["fill", false, 1, false], ["bounce", false, 1, false], ["crit", false, 1, true], ["crit", true, 2, true], ["fill", true, 1, false], ["bounce", true, 1, false]]:
		for start in [-1, 1]:
			await pose(one[0], one[1], start)
			next_side = start
			bot_fires = true
			await until(func(): return phase != "")
			await until(func(): return phase == "")
			tell("%s with %d Enemies from side %d: hits %d, then %s side" % [one[0] if one[0] != "" else "a miss", 2 if one[1] else 1, start, one[2], "the other" if one[3] else "the same"],
				fight.hits == one[2] and next_side == (-start if one[3] else start), [fight.hits, next_side])
	# It cuts through the first and stops in the second: the last contact decides.
	await pose("crit", true, -1)
	next_side = -1
	grids[1].reveal = 0.5
	bot_fires = true
	await until(func(): return phase != "")
	await until(func(): return phase == "")
	tell("cuts through one, Bounces Off the next: the same side", fight.crit == 1 and fight.bounce == 1 and next_side == -1, [fight.crit, fight.bounce, next_side])
	await pose("fill")
	next_side = 1
	grids[0].done = {}
	for pattern in grids[0].patterns:
		for cell in modes_of(0)[mode_now()]:
			grids[0].done[cell] = true
	bot_fires = true
	await until(func(): return phase != "")
	await until(func(): return phase == "")
	tell("nothing to fill: stopped, so the same side", fight.nothing == 1 and next_side == 1, [fight.nothing, next_side])
	await pause(2.0)
	bot_fires = true
	await until(func(): return phase != "")
	tell("the side is still the same after a pause of 2 s", swing_side == 1, swing_side)
	if OS.get_environment("PROTOTYPE_CHECK") != "1":
		for index in impact_sounds.size():
			for did in impact_sounds[index]:
				impact_sounds[index][did].stream.save_to_wav("%s/%d-%s.wav" % [OS.get_environment("PROTOTYPE_CHECK"), index, did])
	await pose("crit")
	# On the other side of the nearest wall.
	for turn in 72:
		var way := Vector2.from_angle(turn * TAU / 72)
		if not game.PrototypeIsClear(raider.position, raider.position + way * 14 * TILE):
			var far := 1.0
			while game.PrototypeIsClear(raider.position, raider.position + way * far):
				far += 4
			raider.position += way * (far - 26)
			grids[0].enemy.position = raider.position + way * 50
			raider.PrototypeAim = way.angle()
			break
	await pause(0.2)
	bot_fires = true
	await until(func(): return phase != "")
	await until(func(): return phase == "")
	tell("a wall protects and does not stop the sword (clear: %s)" % game.PrototypeIsClear(raider.position, grids[0].enemy.position), fight.hits == 0 and swing_at >= 1, [fight.hits, swing_at])
	raider.PrototypeAim = 0.0
	for one in [["fill", true], ["crit", false], ["bounce", true], ["beam", false], ["core", false]]:
		raider.position = Vector2(560, 420)
		lantern = false
		await pose("bounce" if one[0] in ["beam", "core"] else one[0])
		grids[0].enemy.set_physics_process(true)
		var enemy: Node2D = grids[0].enemy
		var end := clock + 25
		await until(func(): return enemy.State == "winding up" or clock > end)
		var began: String = enemy.State
		if one[0] in ["beam", "core"]:
			raider.PrototypeAim = raider.position.angle_to_point(enemy.position)
			lantern = true
			bot_focuses = one[0] == "beam"
		else:
			for mode in 4:
				var result := judge(grids[0], 0, 0, mode)
				if one[0] == "bounce" or is_critical(grids[0], 0, result) == (one[0] == "crit") and not result.fills.is_empty():
					var did := hit(grids[0], 0, mode, grids[0].enemy.position, 0.0, true)
					began += ", did " + did
					break
		var lunged := false
		for tick in 40:
			await get_tree().physics_frame
			lunged = lunged or enemy.State == "lunging"
		bot_focuses = false
		tell("a growl and %s: it lunges %s, %.1f tiles away" % [one[0], one[1], enemy.position.distance_to(raider.position) / TILE], lunged == one[1] and began.begins_with("winding up"), [began, enemy.State])
	get_tree().quit()


func tell(what: String, is_so: bool, found: Variant) -> void:
	print("CHECK %s  %s   (%s)" % ["ok    " if is_so else "FAILED", what, found])
