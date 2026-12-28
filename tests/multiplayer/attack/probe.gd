extends Node
# Plays one part in the session: runs the real game, plays the steps, and reports after each one what this player saw.
# The host leads, so that everyone is in the same step.

const PARTS := ["host", "guest", "onlooker"]
# Where each step begins, too far apart to be in each other's way. No wall or Enemy is near.
const PLACES := {"host": Vector2(500, 560), "guest": Vector2(620, 560), "onlooker": Vector2(740, 560)}
# The same channel as the attacks, so that the host hears of an attack before it hears that the player is done. The host
# passes both on in one other channel, so the attack also comes before the end of the step.
const INPUT_CHANNEL := 1
const SECONDS_BETWEEN_STEPS := 0.5
# What a player can be doing, besides waiting for a condition of the step.
const DONE := "done, and waiting for the others"
const BETWEEN_WAITS := "not waiting for a condition"

var part := OS.get_environment("PROBE_PART")
var screen: SubViewport
var game: Node
# Each part with its player, and what this player sees of the step under way.
var ids := {}
var step: Node
var swings := {}
var notes := {}
# What this player does now, for the report when a step gives up.
var doing := "still joining"

var showed := {}
var since_begin := 0.0
var gave_up := false
# For each thing that players told the others, who did.
var told := {}
# For the host.
var parts_done := 0


func _ready() -> void:
	var main: Node = load("res://scenes/main.tscn").instantiate()
	main.child_entered_tree.connect(func(shown: Node) -> void: if shown.name == "Game": game = shown)
	# The main window only listens to the real mouse; this one can be told where the mouse is.
	screen = SubViewport.new()
	screen.size = get_window().size
	screen.add_child(main)
	add_child(screen)
	if part == "host":
		lead()
	else:
		multiplayer.connected_to_server.connect(func() -> void:
			introduce.rpc_id(1, part)
			doing = DONE)
		# The game stops when it cannot reach the host.
		multiplayer.connection_failed.connect(report_giving_up)


func _process(delta: float) -> void:
	if step != null:
		watch()
	since_begin += delta
	if not gave_up and since_begin > float(OS.get_environment("PROBE_GIVE_UP_AFTER")):
		give_up()


# --- The host leads ---

func lead() -> void:
	introduce(part)
	print("PROBE ", JSON.stringify({"step": "hosting"}))
	doing = DONE
	await until(func() -> bool:
		return ids.size() == PARTS.size() and game.get_node("Raiders").get_child_count() == PARTS.size())
	for next in OS.get_environment("PROBE_STEPS").split(" "):
		parts_done = 0
		tidy_up()
		begin.rpc(next, ids)
		await until(func() -> bool: return parts_done == PARTS.size())
		finish.rpc()
		# So that every Sword is ready again.
		await get_tree().create_timer(SECONDS_BETWEEN_STEPS).timeout
	leave.rpc()
	# The guests go first, so that they do not report a lost connection.
	while not multiplayer.get_peers().is_empty():
		await get_tree().process_frame
	get_tree().quit()


# Does not go on once a player gave up, so that nobody begins another step before the check has everyone's report.
func until(condition: Callable) -> void:
	while gave_up or not condition.call():
		await get_tree().process_frame


# Stalkers stand still, or they could Down someone. A step that needs one wakes it with set_physics_process(true).
func tidy_up() -> void:
	for stalker in game.get_node("TestRoom/Stalkers").get_children():
		stalker.set_physics_process(false)
	for each in PARTS:
		raider_of(each).position = PLACES[each]


# --- Messages ---

@rpc("any_peer", "reliable")
func introduce(who: String) -> void:
	ids[who] = str(maxi(multiplayer.get_remote_sender_id(), 1))


@rpc("authority", "call_local", "reliable")
func begin(next: String, everyone: Dictionary) -> void:
	ids = everyone
	since_begin = 0.0
	doing = BETWEEN_WAITS
	notes = {}
	for each in PARTS:
		swings[each] = []
	step = load("res://tests/multiplayer/attack/%s.gd" % next).new()
	step.name = next
	step.probe = self
	add_child(step)
	# So that what a step does first counts in the frame that follows, like all it does later.
	await get_tree().process_frame
	await step.call("play_" + part)
	doing = DONE
	done.rpc_id(1)


@rpc("any_peer", "call_local", "reliable", INPUT_CHANNEL)
func done() -> void:
	parts_done += 1


# Guests have no connection to each other. On the same channel as done(), so that the host passes it on before the step
# ends.
@rpc("any_peer", "call_local", "reliable", INPUT_CHANNEL)
func pass_on(who: String, what: String) -> void:
	hear.rpc(who, what)


@rpc("authority", "call_local", "reliable")
func hear(who: String, what: String) -> void:
	if not told.has(what):
		told[what] = {}
	told[what][who] = true


@rpc("authority", "call_local", "reliable")
func finish() -> void:
	# An attack can arrive in the same frame as this.
	watch()
	print("PROBE ", JSON.stringify({"step": step.name, "swings": swings, "notes": notes}))
	step.free()


# Everyone stays in the Raid after it, because whoever leaves could cut off the report of someone else. The check stops
# them all.
@rpc("authority", "call_local", "reliable")
func report_giving_up() -> void:
	if gave_up:
		return
	gave_up = true
	print("PROBE ", JSON.stringify({"step": "gave up", "during": step.name if step != null else "joining", "doing": doing}))


@rpc("authority", "reliable")
func leave() -> void:
	get_tree().quit()


# --- Helpers ---

func watch() -> void:
	for each in PARTS:
		var side := side_shown(each)
		var before: String = showed.get(each, "")
		if side != "" and side != before:
			swings[each].append(side)
			tell(swing_seen(each, "begin"))
		elif side == "" and before != "":
			tell(swing_seen(each, "end"))
		showed[each] = side


# In the words that the others wait for. begin_or_end is "begin" or "end".
func swing_seen(who: String, begin_or_end: String) -> String:
	return "see Swing %d of the %s %s" % [swings[who].size(), who, begin_or_end]


func tell(what: String) -> void:
	pass_on.rpc_id(1, part, in_step(what))


func has_told(who: String, what: String) -> bool:
	return told.get(in_step(what), {}).has(who)


func in_step(what: String) -> String:
	return "%s: %s" % [step.name, what]


func raider_of(who: String) -> Node2D:
	return game.get_node("Raiders/" + ids[part if who == "me" else who])


func sword_of(who: String) -> Node2D:
	return raider_of(who).find_child("Weapon", true, false)


# The side of the Swing whose blade this player sees now, or nothing.
func side_shown(who: String) -> String:
	var sword := sword_of(who)
	return sword.ShownSide if sword.get_node("Blade").is_visible_in_tree() else ""


func give_up() -> void:
	# The host began to count first, so it usually gives up first and makes the others report too.
	if part == "host":
		report_giving_up.rpc()
	else:
		report_giving_up()
