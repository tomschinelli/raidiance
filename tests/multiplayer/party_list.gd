# Reads the Party List of a Raid, for the probes that check it.


# The words and the colour of each name that this player reads, in no particular order.
static func read(game: Node) -> Array:
	var rows := game.get_node("PartyList/Rows").get_children().map(func(row: Label) -> Array:
		return [row.text, row.modulate.to_html(false)])
	rows.sort()
	return rows


# The colour that this player sees a Raider wear.
static func worn_by(raider: Node) -> String:
	return raider.get_node("Figure/UpperBody/Colour").modulate.to_html(false)
