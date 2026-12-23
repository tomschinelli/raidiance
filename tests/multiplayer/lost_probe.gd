extends "res://tests/multiplayer/menu_player.gd"
# Plays one part in lost.py.

const Raid := preload("res://tests/multiplayer/raid.gd")

const PARTY_SIZE := 5
# How long the host stands still while two others close their game, so that it hears of both in the same moment.
const HICCUP := 1500
# How long the player who loses the connection walks and attacks before that. Short, or a wall would stop their
# Raider before the host starts to watch it.
const WALK := 0.2
# After this long without input, the Raider of a lost player must stand still. It includes how late the host notices the
# marker with few frames per second.
const STOPS_WITHIN := 1.0
# So that a game that stands still goes on at some time, also when nobody notices.
const LONGEST_STANDSTILL := 40000
# Longer than the silence after which a connection counts as lost, but not so long that it is lost.
const OWN_STANDSTILL := 3500

# What the host sees the Raider of the lost player do, before and after it must stand still. The others never walk.
var walked_before := 0.0
var walked_when_lost := 0.0
var attacks_when_lost := 0


func play() -> void:
	match part:
		"host":
			await play_host()
		"quitter", "other_quitter":
			await join_first_raid()
			await marked("host_hiccups")
		"cut":
			await play_cut()
		"stayer":
			await play_stayer()


func play_host() -> void:
	await host_a_raid(1, PARTY_SIZE)
	keep_stalkers_still()
	for other in ["quitter", "other_quitter", "cut", "stayer"]:
		await marked(other + "_there")
	mark("host_hiccups")
	OS.delay_msec(HICCUP)
	await until(func() -> bool: return raiders() == 3)
	var places := positions()
	mark("quitters_gone")
	watch_the_lost(places)
	await notice("cut", "cut gone", func() -> bool: return raiders() == 2)
	report("lost raider", {"walked_before": walked_before, "walked": walked_when_lost,
			"attacks": attacks_when_lost})
	await marked("stayer_noticed_cut")
	lose_connection("host", "stayer_noticed_host")
	await until(func() -> bool: return raiders() == 1)
	press_escape()
	await click("Leave")
	await click("EndRaid")
	await host_a_raid(2, 3)
	keep_stalkers_still()
	await marked("cut_in_second")
	await marked("stayer_in_second")


func play_cut() -> void:
	await join_first_raid()
	await marked("quitters_gone")
	Input.action_press("move_right")
	Input.action_press("fire")
	await seconds(WALK)
	Input.action_release("move_right")
	Input.action_release("fire")
	lose_connection("cut", "stayer_noticed_cut")
	await until_in_menu()
	report("lost", {"message": message()})
	await join_a_raid(2, 3)
	mark("cut_in_second")
	await until_in_menu()
	report("host closed", {"message": message()})
	await join_a_raid(3, 2)
	report("third raid")
	mark("cut_in_third")
	await marked("stayer_in_third")


func play_stayer() -> void:
	await join_first_raid()
	await marked("quitters_gone")
	await notice("cut", "cut gone", func() -> bool: return raiders() == 2)
	mark("stayer_noticed_cut")
	await notice("host", "host gone", func() -> bool: return current().name == "MainMenu")
	mark("stayer_noticed_host")
	await join_a_raid(2, 3)
	mark("stayer_in_second")
	# The host leaves meanwhile. The silence was this game's own, and the goodbye is there when it goes on.
	# From a physics tick, because Godot asks the network right after those, before the game can notice the time.
	await get_tree().physics_frame
	OS.delay_msec(OWN_STANDSTILL)
	await until_in_menu()
	report("host closed", {"message": message()})
	await host_a_raid(3, 2)
	report("third raid")
	mark("stayer_in_third")
	await marked("cut_in_third")


# The whole game stands still until the others have noticed, and says and hears nothing meanwhile.
func lose_connection(who: String, until_marked: String) -> void:
	mark("lost_" + who)
	var since := Time.get_ticks_msec()
	while not is_marked(until_marked) and Time.get_ticks_msec() - since < LONGEST_STANDSTILL:
		OS.delay_msec(50)


func watch_the_lost(starting_places: Dictionary) -> void:
	await marked("lost_cut")
	await seconds(STOPS_WITHIN)
	var places := positions()
	walked_before = furthest_from(starting_places)
	for raider: Node2D in current().get_node("Raiders").get_children():
		Raid.watch_attacks(raider, func() -> void: attacks_when_lost += 1)
	while raiders() == 3:
		walked_when_lost = max(walked_when_lost, furthest_from(places))
		await get_tree().process_frame


func positions() -> Dictionary:
	var places := {}
	for raider: Node2D in current().get_node("Raiders").get_children():
		places[raider.name] = raider.position
	return places


func furthest_from(places: Dictionary) -> float:
	var now := positions()
	return now.keys().map(func(who: StringName) -> float: return now[who].distance_to(places[who])).max()


# Reports how many seconds after losing them this player notices.
func notice(who: String, what: String, has_noticed: Callable) -> void:
	await marked("lost_" + who)
	var since := Time.get_ticks_msec()
	await until(has_noticed)
	report(what, {"after": (Time.get_ticks_msec() - since) / 1000.0,
			"message": message() if current().name == "MainMenu" else ""})


func join_first_raid() -> void:
	await join_a_raid(1, PARTY_SIZE)
	mark(part + "_there")


func until_in_menu() -> void:
	await until(func() -> bool: return current().name == "MainMenu")
