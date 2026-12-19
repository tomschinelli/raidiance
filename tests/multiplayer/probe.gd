extends Node
# Plays one part in check.py: runs the real game, presses keys, and reports what this player sees.

const REPORT_EVERY := 0.25
const ACT_FROM := 0.3
const FORGE_UNTIL := 2.0
const LEAVE_AT := 4.0
const HOST_LEAVES_AT := 6.0
const GIVE_UP_AFTER := 40.0

var part := OS.get_environment("PROBE_PART")
var keys := OS.get_environment("PROBE_KEYS")
var party_size := int(OS.get_environment("PROBE_PARTY_SIZE"))
var game: Node
var running := 0.0
var since_complete := -1.0
var next_report := 0.0


func _ready() -> void:
	game = load("res://scenes/game.tscn").instantiate()
	add_child(game)


func _process(delta: float) -> void:
	running += delta
	var raiders := game.get_node("Raiders").get_children()
	if since_complete >= 0.0:
		since_complete += delta
	elif raiders.size() == party_size:
		since_complete = 0.0

	if since_complete > ACT_FROM:
		if keys != "":
			Input.action_press(keys)
		if part == "forger" and since_complete < FORGE_UNTIL:
			forge_input(raiders)

	if running > next_report:
		next_report += REPORT_EVERY
		report(raiders)

	if (part == "leaver" and since_complete > LEAVE_AT) \
			or (part == "host" and since_complete > HOST_LEAVES_AT) \
			or running > GIVE_UP_AFTER:
		get_tree().quit()


func forge_input(raiders: Array[Node]) -> void:
	for raider in raiders:
		if raider.name != str(multiplayer.get_unique_id()):
			raider.rpc_id(1, "Steer", Vector2.DOWN, 1.0)


func report(raiders: Array[Node]) -> void:
	var positions := {}
	for raider in raiders:
		positions[raider.name] = [raider.position.x, raider.position.y]
	print("PROBE ", JSON.stringify({
		"me": str(multiplayer.get_unique_id()),
		"since_complete": since_complete,
		"raiders": positions,
	}))
