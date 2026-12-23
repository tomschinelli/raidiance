extends "res://tests/multiplayer/menu_player.gd"
# Plays one part in lost.py.

const PARTY_SIZE := 5
# How long the host stands still while two others close their game, so that it hears of both in the same moment.
const HICCUP := 1500
# So that a game that stands still goes on at some time, also when nobody notices.
const LONGEST_STANDSTILL := 40000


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
	for other in ["quitter", "other_quitter", "cut", "stayer"]:
		await marked(other + "_there")
	mark("host_hiccups")
	OS.delay_msec(HICCUP)
	await until(func() -> bool: return raiders() == 3)
	mark("quitters_gone")
	await notice("cut", "cut gone", func() -> bool: return raiders() == 2)
	await marked("stayer_noticed_cut")
	lose_connection("host", "stayer_noticed_host")
	await until(func() -> bool: return raiders() == 1)
	press_escape()
	await click("Leave")
	await click("EndRaid")
	await host_a_raid(2, 3)
	await marked("cut_in_second")
	await marked("stayer_in_second")


func play_cut() -> void:
	await join_first_raid()
	await marked("quitters_gone")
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
