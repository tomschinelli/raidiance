extends "res://tests/multiplayer/lamps_probe.gd"
# PROTOTYPE. Plays one of the two parts in fight.py: both fight practice dummies and Stalkers with their Lanterns and
# Banelamps, are Downed, and lose the Raid.

const PARTS := ["host", "guest"]
const BESIDE := {"Lines": BESIDE_LINES, "Ring": BESIDE_RING, "Wedge": Vector2(1008, 402)}
# Whether it plays the half with Stalkers that move, or the one with practice dummies.
@export var with_stalkers := false

# In a dark corner, where a Stalker is put too.
const FIGHT_AT := Vector2(96, 400)

# What this computer has of the Wards, each time that something changes.
var sampled := ""
var samples := []


func _process(delta: float) -> void:
	super(delta)
	if sampled != "":
		sample()


# Also the last change, with which it dies. The guest can hear of that before it hears of the death.
func sample() -> void:
	for enemy in stalkers():
		if enemy.name.begins_with(sampled + "_"):
			var numbers := Array(enemy.WardNumbers)
			if samples.is_empty() or samples[-1][1] != numbers:
				samples.append([Time.get_unix_time_from_system(), numbers])
			return


func play() -> void:
	await until(func() -> bool: return current().name == "MainMenu")
	current().get_node("Middle/Rows/Name").text = "Anna" if part == "host" else "Ben"
	if part == "host":
		await host_a_raid(1, 2)
	else:
		await join_a_raid(1, 2)
	if with_stalkers:
		await take_lamps("Lines", "Ring")
		await fight_stalkers()
		await go_down()
		return
	await look("start")
	if part == "host":
		await click_on("Start again with/Choice0")
	await look("only dummies")
	await change_grid_size()
	await take_lamps("Ring", "Lines")
	await grip("host", "DartDummy")
	await grip("guest", "HornedDummy")
	await open_and_close("guest", "StarDummy")
	await fill_together("host focuses", "host", "DartDummy", 3)
	await fill_together("guest focuses", "guest", "HornedDummy", 3)
	# Until the dead ones have come back and every Ward has closed.
	await seconds(3)
	await look("dummies are back")
	await try_wrong_shapes()
	await fill_big_one_alone()


# What both have in the Room.
func look(what: String) -> void:
	await meet(what)
	await seconds(SETTLE_SECONDS)
	var enemies := {}
	for enemy in stalkers():
		enemies[enemy.name] = {"cells": Array(enemy.CellsOfWard()), "dead": enemy.IsDead, "at": place_of(enemy.position)}
	report(what, {"enemies": enemies, "aimed": find_hud().AimedName,
			"grid_size": current().get_node("Options").GridSize})
	await meet(what + " seen")


# While a Pattern is half filled. All grids start anew.
func change_grid_size() -> void:
	if part == "host":
		enemy_like("BigDummy").WardNumbers = PackedFloat32Array([7, 1, 0, 0.5, 1, 0, 21])
	# Until its Ward has closed.
	await seconds(3)
	await look("half filled at 21")
	for choice_and_size in [[1, 14], [0, 7], [2, 21]]:
		if part == "host":
			await click_on("Grid size/Choice%d" % choice_and_size[0])
		await look("changed to %d" % choice_and_size[1])


func find_hud() -> Node:
	return own_raider().find_child("AimedEnemyHud", true, false)


func stalkers() -> Array:
	return current().get_node("TestRoom/Stalkers").get_children().filter(
			func(enemy: Node) -> bool: return not enemy.is_queued_for_deletion())


# The one that is alive and whose name starts like this.
func enemy_like(start: String) -> Node2D:
	for enemy in stalkers():
		if enemy.name.begins_with(start + "_") and not enemy.IsDead:
			return enemy
	return null


func take_lamps(for_host: String, for_guest: String) -> void:
	await put({"host": BESIDE[for_host], "guest": BESIDE[for_guest]})
	await tap("use")
	await seconds(SETTLE_SECONDS)
	await meet("took %s and %s" % [for_host, for_guest])


# One Focuses on it and stops again, and both tell what they see of its grip and hear of the hum.
func grip(focuses: String, target: String) -> void:
	var at := enemy_like(target).position
	await put({"host": at + Vector2(-50, 120), "guest": at + Vector2(50, 120)})
	aim_by(at - own_raider().position)
	# So that it counts as the joypad that vibrates. No action has this button.
	var button := InputEventJoypadButton.new()
	button.button_index = JOY_BUTTON_MISC1
	button.pressed = true
	screen.push_input(button)
	await meet("grips " + target)
	if part == focuses:
		Input.action_press("focus")
	await seconds(0.7)
	report(focuses + " grips", await feel(target))
	await meet("gripped " + target)
	Input.action_release("focus")
	# The grip fades out for a second.
	await seconds(1.5)
	report(focuses + " lets go", await feel(target))
	await meet("let go of " + target)


# The most of each within half a second.
func feel(target: String) -> Dictionary:
	var enemy := enemy_like(target)
	var felt := {"trembles": 0.0, "pulse": 0.0, "moves": 0.0, "hums": [], "vibrates": 0.0}
	var stands_at := enemy.position
	var began := Time.get_ticks_msec()
	while Time.get_ticks_msec() - began < 500:
		await get_tree().process_frame
		felt.trembles = maxf(felt.trembles, enemy.get_node("Figure/Body").position.length())
		felt.pulse = maxf(felt.pulse, enemy.get_node("Figure/GripView").color.a)
		felt.moves = maxf(felt.moves, enemy.position.distance_to(stands_at))
		felt.vibrates = maxf(felt.vibrates, Input.get_joy_vibration_strength(0).x)
	felt.hums = PARTS.filter(func(who: String) -> bool:
		var hum: AudioStreamPlayer2D = raider_of(who).get_node("Lamps/Hum")
		return hum.playing and hum.volume_linear > 0.1)
	return felt


# One Focuses on it until its Ward is open, lets it close again, and both tell what they hear.
func open_and_close(focuses: String, target: String) -> void:
	var at := enemy_like(target).position
	await put({"host": at + Vector2(-50, 120), "guest": at + Vector2(50, 120)})
	aim_by(at - own_raider().position)
	await meet("opens " + target)
	if part == focuses:
		Input.action_press("focus")
	report("opens", await hear(target, 3.2))
	await meet("opened " + target)
	Input.action_release("focus")
	await meet("closes " + target)
	report("closes", await hear(target, 3))
	await meet("closed " + target)


func hear(target: String, for_seconds: float) -> Dictionary:
	var opening := enemy_like(target).get_node("Figure/WardOpening")
	var ticks_before: int = opening.TicksHeard
	var opened_before: int = opening.TimesOpened
	var heard := {"settles": false, "is_open": false, "brightest": 0.0, "ticks_after": [], "opened_after": []}
	var ticks_now := ticks_before
	var began := Time.get_ticks_msec()
	while Time.get_ticks_msec() - began < for_seconds * 1000:
		await get_tree().process_frame
		var after := (Time.get_ticks_msec() - began) / 1000.0
		heard.settles = heard.settles or opening.get_node("Settles").playing
		heard.is_open = heard.is_open or opening.get_node("IsOpen").playing
		heard.brightest = maxf(heard.brightest, opening.Glow)
		if opening.TicksHeard != ticks_now:
			ticks_now = opening.TicksHeard
			heard.ticks_after.append(snappedf(after, 0.01))
		if opening.TimesOpened != opened_before + heard.opened_after.size():
			heard.opened_after.append(snappedf(after, 0.01))
	return heard


# One Focuses on it, and then the other fills its Pattern too, until it is dead for both.
func fill_together(what: String, focuses: String, target: String, mode: int) -> void:
	var at := enemy_like(target).position
	await put({"host": at + Vector2(-50, 120), "guest": at + Vector2(50, 120)})
	samples = []
	sampled = target
	aim_by(at - own_raider().position)
	if part != focuses:
		await tap("mode_%d" % mode)
	await meet(what + " ready")
	if part == focuses:
		Input.action_press("focus")
	await seconds(1.2)
	report(what + " hud", {"aimed": find_hud().AimedName})
	if part != focuses:
		Input.action_press("attack")
	var is_dead := func() -> bool: return enemy_like(target) == null
	await until_or(is_dead, 6)
	Input.action_release("attack")
	Input.action_release("focus")
	sample()
	sampled = ""
	report(what, {"dead": is_dead.call(), "samples": samples})
	await meet(what + " over")


# The guest has the Lines and tries every Mode on what only the Ring and the Wedge fill. Nobody Focuses.
func try_wrong_shapes() -> void:
	for target in ["HornedDummy", "StarDummy"]:
		var at := enemy_like(target).position
		await put({"guest": at + Vector2(0, 120), "host": Vector2(640, 500)})
		var effects := []
		if part == "guest":
			aim_by(at - own_raider().position)
			Input.action_press("attack")
			for mode in range(1, 5):
				await tap("mode_%d" % mode)
				await seconds(0.3)
				effects.append(int(enemy_like(target).WardNumbers[2]))
			Input.action_release("attack")
		await look("wrong on " + target)
		report("wrong effects on " + target, {"effects": effects})


# The Host does it, without any Focusing. A filled Pattern stays, and so does half of one.
func fill_big_one_alone() -> void:
	for lamp_and_mode in [["Ring", 5], ["Wedge", 1], ["Lines", 4]]:
		var lamp: String = lamp_and_mode[0]
		if lamp == "Lines":
			# The guest makes way for the Host: they swap it for the one that lies there.
			var ring: Node2D = current().get_node("TestRoom/Banelamps/Ring")
			await put({"guest": ring.position + Vector2(0, -25), "host": Vector2(640, 500)})
			if part == "guest":
				await tap("use")
			await meet("guest swapped")
			await seconds(SETTLE_SECONDS)
		var lies_at: Node2D = current().get_node("TestRoom/Banelamps/" + lamp)
		if lamp != "Ring":
			await put({"host": lies_at.position + Vector2(0, -25), "guest": Vector2(640, 560)})
			if part == "host":
				await tap("use")
			await seconds(SETTLE_SECONDS)
		await put({"host": Vector2(660, 210)})
		if part == "host":
			aim_by(Vector2(0, -120))
			await tap("mode_%d" % lamp_and_mode[1])
			Input.action_press("attack")
			await seconds(1.5)
			Input.action_release("attack")
		await look("big one half filled with " + lamp)
		if part == "host":
			Input.action_press("attack")
			await seconds(1.8)
			Input.action_release("attack")
		await look("big one filled with " + lamp)


# With Stalkers that move and Strike. Nobody can be Downed yet.
func fight_stalkers() -> void:
	if part == "host":
		await click_on("Invincible/Choice1")
		await click_on("Start again with/Choice1")
	await look("small stalkers too")
	if part == "host":
		enemy_like("Dart").position = FIGHT_AT + Vector2(0, -130)
	await put({"host": FIGHT_AT + Vector2(-30, 0), "guest": FIGHT_AT + Vector2(30, 0)})
	# Before the Host takes its time for the key, because the guest Focuses right away.
	samples = []
	sampled = "Dart"
	if part == "host":
		await tap("mode_3")
	var states := {}
	var speeds := []
	var began := Time.get_ticks_msec()
	while enemy_like("Dart") != null and Time.get_ticks_msec() - began < 15000:
		var stalker := enemy_like("Dart")
		aim_by(stalker.position - own_raider().position)
		Input.action_press("focus" if part == "guest" else "attack")
		await get_tree().physics_frame
		if part == "host" and is_instance_valid(stalker) and Time.get_ticks_msec() - began > 500:
			states[stalker.State] = true
			if stalker.State != "lunging":
				speeds.append(stalker.velocity.length())
	Input.action_release("focus")
	Input.action_release("attack")
	sample()
	sampled = ""
	report("fought a stalker", {"dead": enemy_like("Dart") == null, "states": states.keys(),
			"fastest": speeds.max() if speeds else 0, "samples": samples})
	await meet("fought a stalker")
	await provoke_one()


# Banelight that does not fit, on one that knows of nobody and looks away. It comes and Strikes.
func provoke_one() -> void:
	if part == "host":
		for enemy in stalkers():
			enemy.set_physics_process(enemy.name.begins_with("Star"))
		enemy_like("Star").position = Vector2(96, 260)
	await put({"host": Vector2(96, 420), "guest": Vector2(640, 500)})
	var states := {}
	if part == "host":
		await tap("mode_1")
		var began := Time.get_ticks_msec()
		while Time.get_ticks_msec() - began < 5000:
			aim_by(enemy_like("Star").position - own_raider().position)
			Input.action_press("attack")
			await get_tree().physics_frame
			states[enemy_like("Star").State] = true
		Input.action_release("attack")
	report("provoked one", {"states": states.keys()})
	await meet("provoked one")


# Real Strikes until the guest is Downed. The Host revives them. Then both stand still until the Raid is lost.
func go_down() -> void:
	if part == "host":
		await click_on("Invincible/Choice0")
		enemy_like("Star").position = Vector2(96, 260)
	await put({"guest": Vector2(96, 420), "host": Vector2(700, 600)})
	await until_or(func() -> bool: return raider_of("guest").IsDowned, 25)
	report("guest goes down", {"downed": raider_of("guest").IsDowned})
	await meet("guest is down")
	if part == "host":
		enemy_like("Star").set_physics_process(false)
		enemy_like("Star").position = Vector2(96, 100)
	await put({"host": raider_of("guest").position + Vector2(34, 0)})
	if part == "host":
		Input.action_press("use")
	await until_or(func() -> bool: return not raider_of("guest").IsDowned, 8)
	Input.action_release("use")
	report("guest is revived", {"downed": raider_of("guest").IsDowned})
	await meet("guest is revived")
	if part == "host":
		enemy_like("Star").set_physics_process(true)
	await until_or(func() -> bool: return Raid.result(current()) != "", 45)
	report("raid ends", {"result": Raid.result(current())})
	await meet("raid ended")


func until_or(condition: Callable, at_most_seconds: float) -> void:
	var began := Time.get_ticks_msec()
	while not condition.call() and Time.get_ticks_msec() - began < at_most_seconds * 1000:
		await get_tree().process_frame
