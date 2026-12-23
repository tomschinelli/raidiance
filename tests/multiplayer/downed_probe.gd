extends Node
# Plays one part in downed.py: runs the real game, plays its moment, and reports what this player sees.

const REPORT_EVERY := 0.1
const GIVE_UP_AFTER := 40.0
# On a line, so that the host's Shots fly over the carrier to the dummy. The same as in downed.py.
const HOST_AT := Vector2(500, 500)
const CARRIER_AT := Vector2(640, 500)
const DUMMY_AT := Vector2(800, 500)
# In the carrier's reach only.
const PORTABLE_AT := Vector2(660, 500)
# Right below the carrier, so that walking up leads over them.
const WALKER_AT := Vector2(640, 580)
# Seconds since the Party is complete. Far enough apart that everyone sees one before the next, also with few frames.
const CARRY_AT := 0.6
const STRIKES_AT := 1.8
const USE_AGAIN_AT := 2.8
const WALK_FROM := 3.0
const WALK_UNTIL := 3.6
const FIRE_FROM := 4.2
const FIRE_UNTIL := 4.5
# Then the walker stands right on the carrier and revives them: presses again once without a pause, lets go once, is hurt
# once, taps E so briefly that it is pressed and let go in one frame, and then holds on.
const REVIVER_STANDS_AT := 5.0
const LETS_GO := Vector2(5.3, 6.3)
const PRESSES_AGAIN_AT := 5.9
const IS_HURT := Vector2(6.6, 7.7)
const REVIVER_STRUCK_AT := 7.2
const TAPS_AT := 7.9
const HOLDS_ON := Vector2(8.3, 11.8)
# Both walk off, each their own way, as soon as the carrier stands. After that the walker is Downed, and leaves while
# the carrier revives them.
const APART_UNTIL := 12.2
const WALKER_DOWNED_AT := 12.4
const CARRIER_REVIVES_AT := 12.9
# After the walker has left: the host is Downed, then the carrier, so that the Party is wiped out.
const HOST_DOWNED_AT := 14.8
const CARRIER_DOWNED_AT := 15.6
# Whoever joins a wiped-out Party stands this long with the others before they leave again.
const NEWCOMER_STAYS := 1.0
# The host goes on this long after that, so that a wipe that is noticed again would show.
const HOST_STAYS := 1.0
const PARTY_SIZE := 3
# One more than it takes, because the last must do nothing.
const STRIKES := 4

var part := OS.get_environment("PROBE_PART")
var game: Node
var running := 0.0
var since_complete := -1.0
var next_report := 0.0
var saw_latecomer := false
# How often this computer noticed that the Party is wiped out.
var wipes := 0
var saw_newcomer := false
var with_newcomer := 0.0
var without_newcomer := 0.0
# What this part has done so far, of what it does once.
var done := {}
var used := 0
var watched_guns := {}
# Where each Shot was when it went away, by the Raider who fired it and its name.
var shots := {}


func _ready() -> void:
	var main: Node = load("res://scenes/main.tscn").instantiate()
	main.child_entered_tree.connect(prepare)
	# The main window only listens to the real mouse; this one can be told where the mouse is.
	var own_screen := SubViewport.new()
	own_screen.size = get_window().size
	own_screen.add_child(main)
	add_child(own_screen)


# The launch options start the game as soon as the main node is there. Its Level has not started yet at this point.
func prepare(screen: Node) -> void:
	if screen.name != "Game":
		return
	game = screen
	game.PartyWipedOut.connect(func() -> void: wipes += 1)
	for stalker in game.get_node("TestRoom/Stalkers").get_children():
		stalker.free()
	portable().position = PORTABLE_AT
	game.get_node("TestRoom/Dummies/InFront").position = DUMMY_AT


func _process(delta: float) -> void:
	running += delta
	var raiders := game.get_node("Raiders").get_children()
	watch_shots(raiders)
	saw_latecomer = saw_latecomer or raiders.size() > PARTY_SIZE
	if since_complete >= 0.0:
		since_complete += delta
	elif raiders.size() >= PARTY_SIZE and part != "downed_latecomer" and part != "downed_newcomer":
		since_complete = 0.0
		if part == "downed_host":
			for index in PARTY_SIZE:
				raiders[index].position = [HOST_AT, CARRIER_AT, WALKER_AT][index]

	match part:
		"downed_host":
			look(Vector2.RIGHT)
			hold("fire", since_complete > FIRE_FROM and since_complete < FIRE_UNTIL)
			play_host(raiders)
		"downed_carrier":
			play_carrier(raiders)
		"downed_walker":
			play_walker(raiders)
		"downed_newcomer":
			play_newcomer(delta, raiders)

	if running > next_report:
		next_report = running + REPORT_EVERY
		# After the Raiders had their turn, so that it has what they show in this frame and not in the one before.
		report.call_deferred(raiders)

	var latecomer_saw_it: bool = part == "downed_latecomer" and raiders.any(func(raider: Node) -> bool: return raider.IsDowned)
	if latecomer_saw_it:
		report(raiders)
	if latecomer_saw_it \
			or (part == "downed_host" and without_newcomer > HOST_STAYS and saw_latecomer) \
			or running > GIVE_UP_AFTER:
		get_tree().quit()


func play_host(raiders: Array[Node]) -> void:
	if once("strikes", STRIKES_AT):
		strike(raiders[1], STRIKES)
	if once("stand on the carrier", REVIVER_STANDS_AT):
		raiders[2].position = raiders[1].position
	if once("hurt the reviver", REVIVER_STRUCK_AT):
		strike(raiders[2], 1)
	if once("down the walker", WALKER_DOWNED_AT):
		raiders[1].position = raiders[2].position + Vector2(40, 0)
		strike(raiders[2], STRIKES)
	# Not before the walker is gone.
	if raiders.size() < PARTY_SIZE:
		if once("down the host", HOST_DOWNED_AT):
			strike(own_of(raiders), STRIKES)
		if once("down the carrier again", CARRIER_DOWNED_AT):
			strike(raiders[1], STRIKES)
	if wipes > 0 and raiders.size() == PARTY_SIZE:
		saw_newcomer = true
	elif saw_newcomer:
		without_newcomer += get_process_delta_time()


func play_newcomer(delta: float, raiders: Array[Node]) -> void:
	var others_downed := raiders.filter(func(raider: Node) -> bool: return not is_own(raider) and raider.IsDowned)
	if others_downed.size() == PARTY_SIZE - 1:
		with_newcomer += delta
	if with_newcomer > NEWCOMER_STAYS:
		get_tree().quit()


func once(what: String, at: float) -> bool:
	if since_complete < at or done.has(what):
		return false
	done[what] = true
	return true


func strike(raider: Node, times: int) -> void:
	for count in times:
		raider.TakeStrike(raider.position + Vector2.LEFT)


func play_walker(raiders: Array[Node]) -> void:
	var own := own_of(raiders)
	var walks_off := since_complete > HOLDS_ON.x + 0.5 and since_complete < APART_UNTIL
	hold("move_up", is_during(Vector2(WALK_FROM, WALK_UNTIL)) or walks_off)
	hold("use", is_during(LETS_GO) or is_during(IS_HURT) or is_during(HOLDS_ON))
	# Within one frame, which is always faster than the host can answer.
	if once("press again", PRESSES_AGAIN_AT):
		Input.action_release("use")
		Input.action_press("use")
	if once("tap", TAPS_AT):
		Input.action_press("use")
		Input.action_release("use")
	# Well before the end, because this computer hears of the end a little late.
	hold("fire", own != null and walks_off and own.ReviveProgress > 0.0 and own.ReviveProgress < 0.7)
	if raiders.any(func(raider: Node) -> bool: return raider != own and raider.ReviveProgress > 0.3):
		get_tree().quit()


func is_during(seconds: Vector2) -> bool:
	return since_complete > seconds.x and since_complete < seconds.y


# Once Downed, they try all that a standing Raider can do.
func play_carrier(raiders: Array[Node]) -> void:
	var has_company := raiders.size() >= PARTY_SIZE
	var revives := since_complete > CARRIER_REVIVES_AT and has_company
	hold("use", revives)
	if used == 0 and since_complete > CARRY_AT or used == 1 and since_complete > USE_AGAIN_AT:
		used += 1
		Input.action_press("use")
	var is_downed: bool = raiders.any(func(raider: Node) -> bool: return is_own(raider) and raider.IsDowned)
	hold("move_right", is_downed or is_during(Vector2(HOLDS_ON.x, APART_UNTIL)) or since_complete > 0 and not has_company)
	hold("fire", is_downed)
	look(Vector2.DOWN if is_downed else Vector2.RIGHT)


func hold(action: String, held: bool) -> void:
	if held and not Input.is_action_pressed(action):
		Input.action_press(action)
	# Releasing what is not held counts as letting go too, and would hide a revive that nobody holds.
	elif not held and Input.is_action_pressed(action):
		Input.action_release(action)


func look(aim: Vector2) -> void:
	var screen := game.get_viewport()
	var motion := InputEventMouseMotion.new()
	motion.position = Vector2(screen.size) / 2 + aim * 200
	screen.push_input(motion)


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


func own_of(raiders: Array[Node]) -> Node:
	for raider in raiders:
		if is_own(raider):
			return raider
	return null


func is_own(raider: Node) -> bool:
	return raider.name == str(multiplayer.get_unique_id())


func portable() -> Node:
	return game.get_node("TestRoom/LightSources/Portable")


# Whether this player sees a ring that fills, there on the screen.
func shows_ring(raider: Node, hud: String) -> bool:
	var shows: Node = raider.get_node_or_null(hud)
	return shows != null and shows.visible and shows.find_child("Ring", true, false).is_visible_in_tree()


# Whether this player reads that they are Downed, on whichever Raider it hangs.
func reads_downed(raider: Node) -> bool:
	var notice: CanvasLayer = raider.get_node_or_null("DownedNotice")
	return notice != null and notice.visible


func report(raiders: Array[Node]) -> void:
	var seen := {}
	for raider in raiders:
		var prompt: Node = raider.get_node_or_null("UsePrompt")
		seen[raider.name] = {
			"at": [raider.position.x, raider.position.y],
			"aim": raider.Aim,
			"downed": raider.IsDowned,
			"pose": raider.get_node("Figure/UpperBody").animation,
			"layer": raider.collision_layer,
			"reads_downed": reads_downed(raider),
			"prompt": prompt.Word if prompt else "",
			"revives": str(raider.RevivesPlayerId) if raider.RevivesPlayerId else "",
			"progress": raider.ReviveProgress,
			"ring_at_prompt": shows_ring(raider, "UsePrompt"),
			"ring_in_middle": shows_ring(raider, "DownedNotice"),
			"health_messages": raider.HealthMessagesReceived,
		}
	print("PROBE ", JSON.stringify({
		"me": str(multiplayer.get_unique_id()),
		"holds_use": Input.is_action_pressed("use"),
		"raiders": seen,
		"portable": [portable().position.x, portable().position.y],
		# It follows someone only while they hold it.
		"portable_held": portable().is_processing(),
		"portable_shines": portable().enabled and portable().is_in_group("light_sources"),
		"shots": shots,
		"wipes": wipes,
	}))
