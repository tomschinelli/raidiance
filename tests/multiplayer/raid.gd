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
