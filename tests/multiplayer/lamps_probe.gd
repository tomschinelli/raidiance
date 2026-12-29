extends "res://tests/multiplayer/menu_player.gd"
# PROTOTYPE. Plays one of the two parts in lamps.py. In each step one of them does something, and then both report what
# their own computer shows of both Raiders.

const Raid := preload("res://tests/multiplayer/raid.gd")

const LIGHTS := ["Lantern", "Focus", "Banelight", "Glow", "ShapeOnFloor"]
# From an action until both look, which is much longer than a message takes.
const SETTLE_SECONDS := 0.25
const PANEL := "OptionsPanel/Box/Rows/"
# Beside each Banelamp, in the test Room.
const BESIDE_LINES := Vector2(416, 594)
const BESIDE_RING := Vector2(800, 158)
const ABOVE_WEDGE := Vector2(1008, 402)
const BELOW_WEDGE := Vector2(1008, 462)

var other := "guest" if part == "host" else "host"
# When each Light of each Raider went on or out on this computer.
var changes := []
var were_on := {}
var puts := 0


func _process(_delta: float) -> void:
	if main == null or current().name != "Game":
		return
	for raider in current().get_node("Raiders").get_children():
		var on := LIGHTS.filter(func(light: String) -> bool: return raider.get_node("Lamps/" + light).enabled)
		var who := part_of(raider.name.to_int())
		if on != were_on.get(who, []):
			were_on[who] = on
			changes.append({"time": Time.get_unix_time_from_system(), "who": who, "on": on})


# Without a window it would be tiny, and the panel would lie under the mouse everywhere.
func before_start() -> void:
	screen.size = Vector2i(1152, 648)


func play() -> void:
	await until(func() -> bool: return current().name == "MainMenu")
	current().get_node("Middle/Rows/Name").text = "Anna" if part == "host" else "Ben"
	if part == "host":
		await host_a_raid(1, 2)
		keep_stalkers_still()
	else:
		await join_a_raid(1, 2)
	await seconds(0.5)
	await try_lanterns()
	await try_banelamps()
	await try_options()
	report("changes", {"list": changes})
	await try_second_raid()
	if part == "guest":
		mark("guest_leaves")
		return
	await marked("guest_leaves")
	await until(func() -> bool: return raiders() == 1)
	await seconds(SETTLE_SECONDS)
	report("guest left", see())


func try_lanterns() -> void:
	await step("start", "", func() -> void: pass)
	await step("host aims", "host", func() -> void: aim_by(Vector2(200, 110)))
	await step("guest aims", "guest", func() -> void: aim_by(Vector2(-150, -210)))
	await step("host focuses", "host", func() -> void: Input.action_press("focus"))
	await sample_shaking("host")
	await walk("host walks while it focuses", "host")
	await step("guest focuses", "guest", func() -> void: Input.action_press("focus"))
	await sample_shaking("guest")
	await step("both stop focusing", "both", func() -> void: Input.action_release("focus"))
	await walk("guest walks", "guest")
	await step("guest puts out the lantern", "guest", func() -> void: await tap("lantern"))
	await step("guest focuses in vain", "guest", func() -> void: Input.action_press("focus"))
	await step("guest lights the lantern", "guest", func() -> void:
		Input.action_release("focus")
		await tap("lantern"))


func try_banelamps() -> void:
	await step("nobody has one", "both", func() -> void: Input.action_press("attack"))
	await step("both stop shining", "both", func() -> void: Input.action_release("attack"))
	await put({"host": BESIDE_LINES, "guest": BESIDE_RING})
	await step("both take one", "both", func() -> void: await tap("use"))
	await step("host shines", "host", func() -> void:
		aim_by(Vector2(220, -40))
		Input.action_press("attack"))
	await walk("host walks while it shines", "host")
	await step("guest shines", "guest", func() -> void:
		aim_by(Vector2(-120, 160))
		await tap("mode_3")
		await tap("next_mode")
		Input.action_press("attack"))
	await step("guest holds both", "guest", func() -> void: Input.action_press("focus"))
	await step("both let go", "both", func() -> void:
		Input.action_release("attack")
		Input.action_release("focus"))
	await put({"host": ABOVE_WEDGE})
	await step("host swaps", "host", func() -> void: await tap("use"))
	await put({"guest": BELOW_WEDGE})
	await step("guest swaps", "guest", func() -> void: await tap("use"))


func try_options() -> void:
	await step("both shine", "both", func() -> void:
		aim_by(Vector2(60, -160) if part == "host" else Vector2(-20, 170))
		Input.action_press("attack"))
	await step("host chooses own ways", "host", func() -> void: await click_on("Banelamps/Choice2"))
	await step("host chooses own colours", "host", func() -> void: await click_on("Colour/Choice1"))
	await step("host shows the shapes", "host", func() -> void: await click_on("Shape in beam/Choice1"))
	await step("host moves a slider", "host", func() -> void: await click_on("Beams/LinesReach/Slider", 0.98))
	await step("host slows down the lantern", "host", func() -> void: await click_on("Beams/LanternSpeed/Slider", 0.02))
	# One Strike more than it takes to make someone Downed.
	await step("both are struck while invincible", "host", func() -> void:
		await click_on("Invincible/Choice1")
		Raid.strike(raider_of("host"), 4)
		Raid.strike(raider_of("guest"), 4))
	await step("guest clicks in vain", "guest", func() -> void: await click_on("Banelamps/Choice1"))
	# The mouse is over the panel now, so this press is not for the Banelamp.
	await step("host presses on the panel", "host", func() -> void:
		Input.action_release("attack")
		await frames(5)
		move_mouse_to(control("Banelamps/Choice0").get_global_rect().get_center())
		await frames(5)
		Input.action_press("attack"))
	await step("both are done", "both", func() -> void:
		Input.action_release("attack")
		aim_by(Vector2(60, -160)))
	await walk("guest walks slowly", "guest")


func try_second_raid() -> void:
	if part == "host":
		press_escape()
		await click("BackToLobby")
	await until(func() -> bool: return current().name == "Lobby")
	await meet("in the lobby again")
	if part == "host":
		await click("Start")
	await until(func() -> bool: return raiders() == 2)
	if part == "host":
		keep_stalkers_still()
	await step("second raid", "", func() -> void: pass)
	await put({"host": BESIDE_LINES, "guest": BESIDE_RING})
	await step("both take one again", "both", func() -> void: await tap("use"))
	await step("guest is struck", "host", func() -> void:
		await click_on("Invincible/Choice0")
		Raid.strike(raider_of("guest"), 1))


# One or both do this, and once it had time to get around, both report.
func step(what: String, actor: String, action: Callable) -> void:
	if actor == part or actor == "both":
		await action.call()
	await meet(what + " done")
	await seconds(SETTLE_SECONDS)
	report(what, see())
	await meet(what + " seen")


# Until the other one is here too.
func meet(what: String) -> void:
	mark("%s %s" % [part, what])
	await marked("%s %s" % [other, what])


# Only the Host can put someone somewhere.
func put(places: Dictionary) -> void:
	puts += 1
	await meet("before put %d" % puts)
	if part == "host":
		for raider in current().get_node("Raiders").get_children():
			raider.position = places.get(part_of(raider.name.to_int()), raider.position)
	await seconds(SETTLE_SECONDS)
	await meet("after put %d" % puts)


func walk(what: String, actor: String) -> void:
	var way := "move_left" if actor == "host" else "move_right"
	if part == actor:
		Input.action_press(way)
	await seconds(0.25)
	report(what, {"speed": raider_of(actor).velocity.length()})
	await meet(what)
	Input.action_release(way)
	await seconds(SETTLE_SECONDS)
	await meet(what + " over")


# Which way the beam goes in each tick, with the time, which both computers have in common.
func sample_shaking(who: String) -> void:
	await meet(who + " shakes")
	var samples := []
	for tick in 90:
		await get_tree().physics_frame
		samples.append([Time.get_unix_time_from_system(), rad_to_deg(raider_of(who).get_node("Lamps/Focus").global_rotation)])
	report(who + " shakes", {"samples": samples})
	await meet(who + " shook")


# At the start of a frame. Later in it, nobody would notice that it was just pressed.
func tap(action: String) -> void:
	await frames(1)
	Input.action_press(action)
	await frames(3)
	Input.action_release(action)
	await frames(3)


# Seen from the own Raider.
func aim_by(offset: Vector2) -> void:
	move_mouse_to(screen.get_canvas_transform() * (own_raider().global_position + offset))


func move_mouse_to(place: Vector2) -> void:
	var motion := InputEventMouseMotion.new()
	motion.position = place
	motion.global_position = place
	screen.push_input(motion)


func control(path: String) -> Control:
	return current().get_node(PANEL + path)


# At this share of its width.
func click_on(path: String, along := 0.5) -> void:
	var area := control(path).get_global_rect()
	var place := area.position + area.size * Vector2(along, 0.5)
	move_mouse_to(place)
	for pressed in [true, false]:
		var mouse := InputEventMouseButton.new()
		mouse.button_index = MOUSE_BUTTON_LEFT
		mouse.button_mask = MOUSE_BUTTON_MASK_LEFT if pressed else 0
		mouse.pressed = pressed
		mouse.position = place
		mouse.global_position = place
		screen.push_input(mouse)
		await frames(5)


func part_of(player_id: int) -> String:
	return "host" if player_id == 1 else "guest"


func raider_of(who: String) -> Node2D:
	for raider in current().get_node("Raiders").get_children():
		if part_of(raider.name.to_int()) == who:
			return raider
	return null


func see() -> Dictionary:
	var game := current()
	var seen := {"banelamps": {}, "options": Array(game.get_node("Options").Values), "panel": see_panel()}
	for raider in game.get_node("Raiders").get_children():
		seen[part_of(raider.name.to_int())] = see_raider(raider)
	for lamp in game.get_node("TestRoom/Banelamps").get_children():
		seen.banelamps[lamp.name] = {"holder": part_of(lamp.HolderId) if lamp.HolderId != 0 else "",
				"at": place_of(lamp.position), "shows": lamp.visible}
	return seen


func see_raider(raider: Node2D) -> Dictionary:
	var lights := {}
	for light in LIGHTS:
		var node: PointLight2D = raider.get_node("Lamps/" + light)
		if node.enabled:
			lights[light] = {"at": place_of(node.global_position), "facing": rad_to_deg(node.global_rotation),
					"tiles": node.texture_scale * node.texture.get_width() / 64, "colour": node.color.to_html(false)}
	return {"at": place_of(raider.position), "aim": rad_to_deg(raider.Aim), "shake": rad_to_deg(raider.Shake),
			"mode": raider.Mode, "lights": lights, "in_hands": raider.get_node("Figure/UpperBody/Banelamp").visible,
			"downed": raider.IsDowned, "health": raider.HealthFraction}


# What the panel shows: the number of the chosen button in each row, and where some sliders are.
func see_panel() -> Dictionary:
	var shown := {}
	for row in ["Banelamps", "Colour", "Shape in beam", "Invincible"]:
		var buttons := control(row).get_children().filter(func(child: Node) -> bool: return child is Button)
		shown[row] = range(buttons.size()).filter(func(index: int) -> bool: return buttons[index].button_pressed)
	for slider in ["LinesReach", "LanternSpeed"]:
		shown[slider] = control("Beams/%s/Slider" % slider).value
	return shown


func place_of(spot: Vector2) -> Array:
	return [roundf(spot.x), roundf(spot.y)]
