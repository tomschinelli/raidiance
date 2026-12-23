extends Node
# Plays one part in check.py: runs the real game, presses keys, and reports what this player sees.

const REPORT_EVERY := 0.25
const ACT_FROM := 0.3
const FORGE_UNTIL := 2.0
const SHOOT_UNTIL := 2.0
# Right of where the shooter starts, so that its Shots stop at the dummy and burst beside it.
const DUMMY_AT := Vector2(840, 344)
# Right of where the switcher starts, in its reach and out of everyone else's.
const SWITCHABLE_AT := Vector2(720, 384)
# Below and between where the leaver and the grabber start, in their reach and out of everyone else's.
const PORTABLE_AT := Vector2(660, 450)
# Both grab the portable Light Source at once. If the grabber got it, they put it down and the leaver takes it, who
# then walks off with it and leaves the game. Whoever has it holds the trigger, but not while putting it down.
const HOLD_FIRE_UNTIL := 1.2
const GRABBER_PUTS_DOWN_AT := 1.6
const LEAVER_TAKES_AT := 2.2
const LEAVER_WALKS_FROM := 2.8
const LEAVER_WALKS_UNTIL := 3.3
# Above where everyone starts in Light, looking down at them from out of their way.
const STALKER_AT := Vector2(640, 100)
# Behind the wall in the dark, where it can only Sense the Shots; the same as in check.py.
const LISTENER_AT := Vector2(1000, 640)
# In the way of the shooter's Shots, short of the dummy: the third Shot kills it and the rest go on to the dummy.
const VICTIM_AT := Vector2(790, 344)
# In the Hurt Radius of the cone from the wall, far enough from its middle to outlive the session.
const BURNING_AT := Vector2(990, 170)
# In the dark below the Raiders, looking up at them.
const INTERRUPTED_AT := Vector2(800, 690)
# How far into its wind-up Light stops it, so that even with few frames per second everyone hears it growl first.
const INTERRUPT_AFTER := 0.15
# Along the wall behind the listener, until the host moves it across the listener's way to the Shots. That leaves
# one tile free, at the far end from where the listener has to go. The same as in check.py.
const CRATE_SIZE_IN_TILES := Vector2i(8, 1)
const CRATE_AT := Vector2(960, 704)
const CRATE_MOVED_TO := Vector2(960, 448)
const LEAVE_AT := 4.0
const HOST_LEAVES_AT := 8.0
const GIVE_UP_AFTER := 40.0

var part := OS.get_environment("PROBE_PART")
var keys := OS.get_environment("PROBE_KEYS")
var party_size := int(OS.get_environment("PROBE_PARTY_SIZE"))
var game: Node
var running := 0.0
var since_complete := -1.0
# The Raiders who were there once the Party was complete.
var party: Array[StringName] = []
var next_report := 0.0
# Where each Shot was when it went away, by the Raider who fired it and its name.
var shots := {}
var watched_guns := {}
var switched := false
var grabbed := false
var grabbed_again := false
# The names of the Stalkers that ever looked or sounded as if a Shot had hit them.
var hits_shown := {}
# For each time the Stalker growled, how far from it that sounded when it began.
var growls: Array[float] = []
var was_growling := false
# Whether the Stalker that Light stops while it winds up was heard to growl, and to growl to the end.
var interrupted_growled := false
var interrupted_growled_to_the_end := false
var interrupted_wound_up_for := 0.0
# The Light that stops it, which only the host needs.
var interrupting_light: Node2D


func _ready() -> void:
	var main: Node = load("res://scenes/main.tscn").instantiate()
	main.child_entered_tree.connect(prepare)
	play_in_own_screen(main)
	dummy().position = DUMMY_AT
	switchable().position = SWITCHABLE_AT
	portable().position = PORTABLE_AT


# The launch options start the game as soon as the main node is there. Its Level has not started yet at this point.
func prepare(screen: Node) -> void:
	if screen.name != "Game":
		return
	game = screen
	place_stalkers()
	crate().position = CRATE_AT
	crate().SizeInTiles = CRATE_SIZE_IN_TILES


# Before the game starts, because a Stalker looks and wanders from where it is placed.
func place_stalkers() -> void:
	listener().position = LISTENER_AT
	add_still_stalker("Victim", VICTIM_AT)
	add_still_stalker("Burning", BURNING_AT)
	add_still_stalker("Interrupted", INTERRUPTED_AT)
	interrupted().rotation = -PI * 0.6
	# Not emitted when something stops the sound.
	interrupted().get_node("Figure/GrowlSound").finished.connect(
			func() -> void: interrupted_growled_to_the_end = true)
	stalker().position = STALKER_AT
	stalker().rotation = PI / 2
	# Until the Party is complete, or it could lunge onto a starting spot and so move everyone after it to another.
	stalker().ready.connect(func() -> void: stalker().set_physics_process(false))


# It stays where it is, so that nothing but the Shots or the Light there decides what happens to it.
func add_still_stalker(its_name: String, at: Vector2) -> void:
	var still: Node2D = load("res://scenes/stalker.tscn").instantiate()
	still.name = its_name
	still.position = at
	still.ready.connect(func() -> void: still.set_physics_process(false))
	game.get_node("TestRoom/Stalkers").add_child(still)


# The main window only listens to the real mouse; this one can be told where the mouse is. Everyone plays
# in one, so that the game's nodes have the same paths everywhere.
func play_in_own_screen(main: Node) -> void:
	var own_screen := SubViewport.new()
	own_screen.size = get_window().size
	own_screen.add_child(main)
	add_child(own_screen)


func _process(delta: float) -> void:
	running += delta
	var raiders := game.get_node("Raiders").get_children()
	watch_shots(raiders)
	watch_hits_shown()
	watch_growls()
	if part == "host":
		interrupt_wind_up(delta)
	if since_complete >= 0.0:
		since_complete += delta
	elif raiders.size() == party_size:
		since_complete = 0.0
		if part == "host":
			crate().position = CRATE_MOVED_TO
			interrupted().set_physics_process(true)
			stalker().set_physics_process(true)
		party.assign(raiders.map(func(raider: Node) -> StringName: return raider.name))

	if since_complete > ACT_FROM:
		if keys != "":
			Input.action_press(keys)
		if part == "forger" and since_complete < FORGE_UNTIL:
			forge_input(raiders)
		if part == "shooter":
			shoot_right()
		if part == "switcher":
			switch_once()
		if part in ["leaver", "grabber"]:
			carry()

	# The reports come at the end of the frame, once everything has moved to where this player sees it.
	if running > next_report:
		next_report += REPORT_EVERY
		report.call_deferred()

	# Joins after the Light Source was switched and the Stalker killed, and must find them as everyone else left
	# them. The Stalker only counts as dead for it once the host's health has reached it and it has vanished
	# (which takes a frame more), so that it does not leave before that, and gives up and fails after a while if it never does.
	var latecomer_saw_it: bool = part == "latecomer" and has_own_raider(raiders) and switchable().IsOn \
			and ((victim().HealthLeft == 0.0 and victim().collision_layer == 0) or running > GIVE_UP_AFTER - 5.0)
	if latecomer_saw_it:
		report.call_deferred()
	if latecomer_saw_it \
			or (part == "leaver" and since_complete > LEAVE_AT) \
			or (part == "host" and since_complete > HOST_LEAVES_AT) \
			or running > GIVE_UP_AFTER:
		get_tree().quit()


func switch_once() -> void:
	if switched:
		Input.action_release("use")
		return
	Input.action_press("use")
	switched = true


# Presses E for one frame at a time, because holding it is not pressing it again.
func carry() -> void:
	Input.action_release("use")
	var carries := str(multiplayer.get_unique_id()) in carrying()
	if carries and since_complete < HOLD_FIRE_UNTIL:
		Input.action_press("fire")
	else:
		Input.action_release("fire")
	if not grabbed:
		grabbed = true
		Input.action_press("use")
	elif not grabbed_again and since_complete > (LEAVER_TAKES_AT if part == "leaver" else GRABBER_PUTS_DOWN_AT):
		grabbed_again = true
		if carries == (part == "grabber"):
			Input.action_press("use")
	if part == "leaver":
		if since_complete > LEAVER_WALKS_FROM and since_complete < LEAVER_WALKS_UNTIL:
			Input.action_press("move_down")
		else:
			Input.action_release("move_down")


# The Raiders who look as if they carry something.
func carrying() -> Array:
	return game.get_node("Raiders").get_children().filter(func(raider: Node) -> bool:
		return raider.get_node("Figure/UpperBody").animation == &"carry"
	).map(func(raider: Node) -> String: return str(raider.name))


func has_own_raider(raiders: Array[Node]) -> bool:
	return raiders.any(func(raider: Node) -> bool: return raider.name == str(multiplayer.get_unique_id()))


# Not for the latecomer, who leaves meanwhile: input for a Raider the host just removed is an error there.
func forge_input(raiders: Array[Node]) -> void:
	for raider in raiders:
		if raider.name in party and raider.name != str(multiplayer.get_unique_id()):
			raider.rpc_id(1, "Steer", Vector2.DOWN, 1.0, true)


func shoot_right() -> void:
	var screen := game.get_viewport()
	var motion := InputEventMouseMotion.new()
	motion.position = Vector2(screen.size) / 2 + Vector2.RIGHT * 200
	screen.push_input(motion)
	if since_complete < SHOOT_UNTIL:
		Input.action_press("fire")
	else:
		Input.action_release("fire")


func watch_shots(raiders: Array[Node]) -> void:
	for raider in raiders:
		var gun: Node = raider.get_node("Gun")
		if not watched_guns.has(gun):
			watched_guns[gun] = true
			gun.child_entered_tree.connect(watch_shot.bind(str(raider.name)))


func watch_shot(shot: Node, shooter: String) -> void:
	if shot is Node2D:
		shot.tree_exiting.connect(func() -> void:
			shots["%s/%s" % [shooter, shot.name]] = [shot.global_position.x, shot.global_position.y])


func watch_hits_shown() -> void:
	for enemy: Node in [victim(), burning()]:
		if enemy.get_node("Figure/HitSound").playing or enemy.get_node("Figure").modulate.r > 1.0:
			hits_shown[enemy.name] = true


func watch_growls() -> void:
	var sound: AudioStreamPlayer2D = stalker().get_node("Figure/GrowlSound")
	if sound.playing and not was_growling:
		growls.append(sound.global_position.distance_to(stalker().position))
	was_growling = sound.playing
	interrupted_growled = interrupted_growled or interrupted().get_node("Figure/GrowlSound").playing


# Holds it still in its wind-up for a moment, then puts Light on it until that has stopped it.
func interrupt_wind_up(delta: float) -> void:
	if interrupting_light:
		if interrupted().State != "winding up":
			interrupted().set_physics_process(false)
			interrupting_light.get_parent().remove_child(interrupting_light)
			interrupting_light.free()
			interrupting_light = null
	elif interrupted().State == "winding up":
		interrupted_wound_up_for += delta
		interrupted().set_physics_process(interrupted_wound_up_for > INTERRUPT_AFTER)
		if interrupted_wound_up_for > INTERRUPT_AFTER:
			interrupting_light = load("res://scenes/wall_light_source.tscn").instantiate()
			interrupting_light.position = interrupted().position
			interrupting_light.HurtRadiusInTiles = 1.0
			interrupting_light.HurtPerSecondAtCentre = 1.0
			game.get_node("TestRoom/LightSources").add_child(interrupting_light)


func prompt() -> String:
	var own: Node = game.get_node_or_null("Raiders/%s/UsePrompt" % multiplayer.get_unique_id())
	return own.Word if own else ""


func switchable() -> Node:
	return game.get_node("TestRoom/LightSources/Switchable")


func portable() -> Node:
	return game.get_node("TestRoom/LightSources/Portable")


# There are no crates yet, but a wall that moves is in the way just like one.
func crate() -> Node:
	return game.get_node("TestRoom/Walls/Block")


func stalker() -> Node:
	return game.get_node("TestRoom/Stalkers/NorthWest")


func victim() -> Node:
	return game.get_node("TestRoom/Stalkers/Victim")


func burning() -> Node:
	return game.get_node("TestRoom/Stalkers/Burning")


func interrupted() -> Node:
	return game.get_node("TestRoom/Stalkers/Interrupted")


func listener() -> Node:
	return game.get_node("TestRoom/Stalkers/SouthEast")


# Where its circling sounds from, or nothing while it is silent.
func heard_at(enemy: Node) -> Array:
	var sound: AudioStreamPlayer2D = enemy.get_node("Figure/CirclingSound")
	return [sound.global_position.x, sound.global_position.y] if sound.playing else []


# What the debug view says, which only the host has.
func rules_on(enemy: Node) -> Array:
	var view: Node = game.get_node_or_null("LevelOverseerView")
	return Array(view.Describe(enemy).split("\n")) if view else []


func rules_on_each(raiders: Array[Node]) -> Dictionary:
	var rules := {}
	for raider in raiders:
		rules[raider.name] = rules_on(raider)
	return rules


func health_messages(raiders: Array[Node]) -> Dictionary:
	var told := {}
	for raider in raiders:
		told[raider.name] = raider.HealthMessagesReceived
	return told


func dummy() -> Node:
	return game.get_node("TestRoom/Dummies/InFront")


func report() -> void:
	var raiders := game.get_node("Raiders").get_children()
	var positions := {}
	var drawn_at := {}
	for raider in raiders:
		positions[raider.name] = [raider.position.x, raider.position.y]
		drawn_at[raider.name] = [raider.ShownPosition.x, raider.ShownPosition.y]
	print("PROBE ", JSON.stringify({
		"me": str(multiplayer.get_unique_id()),
		"since_complete": since_complete,
		"raiders": positions,
		# Where this player sees them, as the figures glide after the positions that the host sends.
		"drawn_at": drawn_at,
		"shots": shots,
		"dummy_hurt": dummy().HurtTaken,
		# Stands inside the Hurt Radius of the cone from the wall.
		"lit_dummy_hurt": game.get_node("TestRoom/Dummies/Beside").HurtTaken,
		"stalker": [stalker().position.x, stalker().position.y],
		"stalker_aim": stalker().Aim,
		"stalker_state": stalker().State,
		"stalker_heard_at": heard_at(stalker()),
		"stalker_rules": rules_on(stalker()),
		"growls": growls,
		"interrupted_state": interrupted().State,
		"interrupted_growled": interrupted_growled,
		"interrupted_growled_to_the_end": interrupted_growled_to_the_end,
		"raider_rules": rules_on_each(raiders),
		# How often the host has told this player about each Raider's health.
		"health_messages": health_messages(raiders),
		"victim_health": victim().HealthLeft,
		"victim_state": victim().State,
		"victim_layer": victim().collision_layer,
		"burning_health": burning().HealthLeft,
		"hits_shown": hits_shown.keys(),
		"listener": [listener().position.x, listener().position.y],
		"listener_state": listener().State,
		"listener_rules": rules_on(listener()),
		"listener_heard_at": heard_at(listener()),
		"switchable_on": switchable().IsOn,
		"carrying": carrying(),
		"portable": [portable().position.x, portable().position.y],
		"portable_shines": portable().enabled and portable().is_in_group("light_sources"),
		"prompt": prompt(),
	}))
