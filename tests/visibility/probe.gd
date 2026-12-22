extends Node
# Plays one instance of one part of check.py, whose script has the name of that part.


func _ready() -> void:
	var player: Node = load("res://tests/visibility/%s.gd" % OS.get_environment("PROBE_PART")).new()
	# The same in every instance, because messages between them find it by its path.
	player.name = "Player"
	add_child(player)
