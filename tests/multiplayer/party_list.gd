# Reads the Party List of a Raid, for the probes that check it.


# Each row that this player reads, in no particular order.
static func read(game: Node) -> Array:
	var rows := game.get_node("PartyList/Rows").get_children().map(func(row: Label) -> String:
		return row.text)
	rows.sort()
	return rows
