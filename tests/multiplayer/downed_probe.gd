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
const HOST_LEAVES_FROM := 6.5
const PARTY_SIZE := 3
# One more than it takes, because the last must do nothing.
const STRIKES := 4

var part := OS.get_environment("PROBE_PART")
var game: Node
var running := 0.0
var since_complete := -1.0
var next_report := 0.0
var saw_latecomer := false
var struck := false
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
	elif raiders.size() >= PARTY_SIZE and part != "downed_latecomer":
		since_complete = 0.0
		if part == "downed_host":
			for index in PARTY_SIZE:
				raiders[index].position = [HOST_AT, CARRIER_AT, WALKER_AT][index]

	match part:
		"downed_host":
			look(Vector2.RIGHT)
			hold("fire", since_complete > FIRE_FROM and since_complete < FIRE_UNTIL)
			if since_complete > STRIKES_AT and not struck:
				struck = true
				for strike in STRIKES:
					raiders[1].TakeStrike(CARRIER_AT + Vector2.LEFT)
		"downed_carrier":
			play_carrier(raiders)
		"downed_walker":
			hold("move_up", since_complete > WALK_FROM and since_complete < WALK_UNTIL)

	if running > next_report:
		next_report = running + REPORT_EVERY
		report(raiders)

	var latecomer_saw_it: bool = part == "downed_latecomer" and raiders.any(func(raider: Node) -> bool: return raider.IsDowned)
	if latecomer_saw_it:
		report(raiders)
	if latecomer_saw_it \
			or (part == "downed_host" and since_complete > HOST_LEAVES_FROM and saw_latecomer and raiders.size() == PARTY_SIZE) \
			or running > GIVE_UP_AFTER:
		get_tree().quit()


# Once Downed, they try all that a standing Raider can do.
func play_carrier(raiders: Array[Node]) -> void:
	Input.action_release("use")
	if used == 0 and since_complete > CARRY_AT or used == 1 and since_complete > USE_AGAIN_AT:
		used += 1
		Input.action_press("use")
	var is_downed: bool = raiders.any(func(raider: Node) -> bool: return is_own(raider) and raider.IsDowned)
	hold("move_right", is_downed)
	hold("fire", is_downed)
	look(Vector2.DOWN if is_downed else Vector2.RIGHT)


func hold(action: String, held: bool) -> void:
	if held:
		Input.action_press(action)
	else:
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


func is_own(raider: Node) -> bool:
	return raider.name == str(multiplayer.get_unique_id())


func portable() -> Node:
	return game.get_node("TestRoom/LightSources/Portable")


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
			"health_messages": raider.HealthMessagesReceived,
		}
	print("PROBE ", JSON.stringify({
		"me": str(multiplayer.get_unique_id()),
		"raiders": seen,
		"portable": [portable().position.x, portable().position.y],
		# It follows someone only while they hold it.
		"portable_held": portable().is_processing(),
		"portable_shines": portable().enabled and portable().is_in_group("light_sources"),
		"shots": shots,
	}))
