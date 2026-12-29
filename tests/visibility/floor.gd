extends "part.gd"
# For comparing the rules with the picture at many spots of the floor.

const SECOND_PLAYER := 999


# Brightness tells where Light reaches only on a floor without joints, cracks and rubble. It is laid in
# pieces as large as the real floor's, because Godot lights each piece with only so many Lights.
func lay_even_floor() -> void:
	var room := game.get_node("TestRoom")
	var floor_art: Node2D = room.get_node("Floor")
	var piece := float(floor_art.get_child(0).rendering_quadrant_size * 32)
	var size := Vector2(floor_art.SizeInTiles * 32)
	for x in range(0, size.x, piece):
		for y in range(0, size.y, piece):
			var even := Polygon2D.new()
			even.color = Color(0.36, 0.38, 0.44)
			var corner := Vector2(x, y)
			var far := (corner + Vector2(piece, piece)).min(size)
			even.polygon = PackedVector2Array([corner, Vector2(far.x, y), far, Vector2(x, far.y)])
			floor_art.add_sibling(even)
	floor_art.hide()
	# Nor do the dummies belong on it, with their writing.
	for dummy in room.get_node("Dummies").get_children():
		dummy.hide()
		dummy.get_node("Writing").hide()
	# Gone rather than hidden, because each frame decides anew whether the grid of a practice dummy shows.
	for dummy in room.get_node("PracticeDummies").get_children():
		dummy.free()
	# Nor the words of the Party List, which lie over its top left.
	game.get_node("PartyList").hide()


# Everywhere on the floor that no wall or Light Source is drawn over.
func open_spots(spacing: int) -> Array[Vector2]:
	var room := game.get_node("TestRoom")
	var taken: Array[Rect2] = []
	for wall in room.get_node("Walls").get_children():
		taken.append(Rect2(wall.position, wall.SizeInTiles * 32).grow(1))
	for light in room.get_node("LightSources").get_children():
		if light.get_node("Sprite").visible:
			taken.append(Rect2(light.position, Vector2.ZERO).grow(14))
	var spots: Array[Vector2] = []
	var size: Vector2i = room.get_node("Floor").SizeInTiles * 32
	for x in range(0, size.x, spacing):
		for y in range(0, size.y, spacing):
			var spot := Vector2(x, y)
			if not taken.any(func(area: Rect2) -> bool: return area.has_point(spot)):
				spots.append(spot)
	return spots
