# Reads and changes a Raid, for the probes that do so.


# What this player reads about how the Raid ended, or nothing.
static func result(screen: Node) -> String:
	if screen.name != "Game":
		return ""
	var notice: CanvasLayer = screen.get_node("RaidResultNotice")
	return notice.get_node("Words").text if notice.visible else ""


# For the host only.
static func strike(raider: Node, times: int) -> void:
	for count in times:
		raider.TakeStrikeOnHost(raider.position + Vector2.LEFT)


# Before the Stalkers have done anything. Else they could wipe out the Party, which ends the Raid.
static func remove_stalkers(game: Node) -> void:
	for stalker in game.get_node("TestRoom/Stalkers").get_children():
		stalker.free()


# Calls it whenever this player sees the Raider attack, whatever the Weapon. Asking again for the same Raider does nothing.
static func watch_attacks(raider: Node, on_attack: Callable) -> void:
	var weapon := raider.get_node("Weapon")
	if not weapon.is_connected("Fired", on_attack):
		weapon.connect("Fired", on_attack)


# Notes where each Shot was when it went away, by the Raider who fired it and its name. Asking again does nothing.
static func watch_shots(raiders: Array[Node], shots: Dictionary) -> void:
	for raider in raiders:
		var weapon := raider.get_node("Weapon")
		if not weapon.has_meta("shots_watched"):
			weapon.set_meta("shots_watched", true)
			var shooter := str(raider.name)
			weapon.child_entered_tree.connect(func(shot: Node) -> void:
				if shot is Node2D:
					shot.tree_exiting.connect(func() -> void:
						shots["%s/%s" % [shooter, shot.name]] = [shot.global_position.x, shot.global_position.y]))
