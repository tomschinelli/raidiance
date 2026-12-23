extends "res://tests/multiplayer/menu_player.gd"
# Plays one part in back.py.

const NAMES := {"host": "Anna", "fighter": "Ben", "slow": "Cleo", "newcomer": "Dora"}
const FIGHT := 1.0
const STANDSTILL := 1500

var raids := 0


func play() -> void:
	main.child_entered_tree.connect(func(child: Node) -> void:
		if child.name == "Game":
			raids += 1
			child.ready.connect(report_level.bind("start of raid %d" % raids, child)))
	if NAMES.has(part):
		await until(func() -> bool: return current().name == "MainMenu")
		current().get_node("Middle/Rows/Name").text = NAMES[part]
	match part:
		"launched_host":
			await play_launched_host()
		"launched_guest":
			await play_launched_guest()
		"host":
			await play_host()
		"newcomer":
			await play_newcomer()
		_:
			await play_guest()


func play_launched_host() -> void:
	await until(func() -> bool: return own_raider() != null)
	report("hosting")
	await until(func() -> bool: return raiders() == 2)
	await marked("launched_guest_there")
	press_escape()
	await click("BackToLobby")
	await report_back()
	await marked("launched_guest_back")
	await click("RouterQuestion/Buttons/No")
	await click("Start")
	await report_raid("next raid", 2)
	await marked("launched_guest_in_next")
	press_escape()
	await click("Leave")
	await click("EndRaid")
	await until(func() -> bool: return current().name == "MainMenu")


func play_launched_guest() -> void:
	await until(func() -> bool: return raiders() == 2)
	mark("launched_guest_there")
	await report_back()
	mark("launched_guest_back")
	await report_raid("next raid", 2)
	mark("launched_guest_in_next")
	await until(func() -> bool: return current().name == "MainMenu")
	report("host left", {"message": message()})


func play_host() -> void:
	await host_a_raid(1, 3)
	await marked("fighter_fights")
	await marked("slow_fights")
	report_level("end of raid 1", current())
	press_escape()
	await click("BackToLobby")
	await report_back()
	mark("host_back")
	await report_someone_new()
	for other in ["fighter", "slow", "newcomer"]:
		await marked(other + "_saw_someone_new")
	await click("Start")
	await report_raid("second raid", 4)
	for other in ["fighter", "slow", "newcomer"]:
		await marked(other + "_in_second")

	mark("slow_stands_still")
	await marked("slow_still")
	var own_name := own_raider().name
	end_raid_and_start_next()
	# The old Raid is still there, because the slow one has not answered. News about it that was under way comes now.
	var old_raid := main.get_children().filter(func(child: Node) -> bool: return child.name == "Game")[0] as Node
	old_raid.get_node("Raiders/%s" % own_name).IsDowned = true
	report("late news", {"downed": old_raid.get_node("Raiders/%s" % own_name).IsDowned,
			"shows": old_raid.find_children("*", "CanvasLayer", true, false).filter(
					func(layer: CanvasLayer) -> bool: return layer.visible).map(
					func(layer: CanvasLayer) -> String: return layer.name)})
	await frames(2)
	var waiting: Label = current().find_child("Waiting", true, false)
	report("waiting for slow", {"says": waiting.text if waiting != null and waiting.is_visible_in_tree() else "",
			"may_start": button_shows("Start")})
	await until(func() -> bool: return raiders() == 4)
	# Before anyone else can know that this Raid has begun.
	end_raid_and_start_next()
	await until(func() -> bool: return raiders() == 4)

	mark("newcomer_goes")
	await marked("newcomer_still")
	end_raid_and_start_next()
	await report_raid("last raid", 3)
	mark("last_raid")
	await marked("fighter_done")
	await marked("slow_done")


func play_guest() -> void:
	await join_a_raid(1, 3)
	if part == "fighter":
		press_escape()
		await until(func() -> bool: return button_shows("Resume"))
		report("menu", {"has_back": button_shows("BackToLobby")})
		press_escape()
	# Held down until the end, so that the host is always sent something.
	Input.action_press("move_down" if part == "fighter" else "move_right")
	Input.action_press("fire")
	await seconds(FIGHT)
	mark(part + "_fights")
	await report_back()
	await play_from_the_lobby()
	if part == "slow":
		await stand_still("slow_stands_still", "slow_still")
	await marked("last_raid")
	await report_raid("last raid", 3)
	mark(part + "_done")
	# Whoever quits before the other has looked takes their Raider out of the last Raid.
	await marked("fighter_done")
	await marked("slow_done")


func play_newcomer() -> void:
	await marked("host_back")
	await join()
	await play_from_the_lobby()
	await stand_still("newcomer_goes", "newcomer_still")


func play_from_the_lobby() -> void:
	await report_someone_new()
	mark(part + "_saw_someone_new")
	await report_raid("second raid", 4)
	mark(part + "_in_second")


# In one frame, faster than any player could.
func end_raid_and_start_next() -> void:
	button("BackToLobby").pressed.emit()
	button("Start").pressed.emit()


# The whole game stops for a moment, and hears of what the host does meanwhile only after it.
func stand_still(once_marked: String, then_mark: String) -> void:
	await marked(once_marked)
	mark(then_mark)
	OS.delay_msec(STANDSTILL)


func report_back() -> void:
	await until(func() -> bool: return current().name == "Lobby")
	report("back", {"names": names(), "message": message(), "may_start": button_shows("Start"),
			"pointer": Input.mouse_mode == Input.MOUSE_MODE_VISIBLE})


func report_someone_new() -> void:
	await until(func() -> bool: return names().size() == 4)
	report("someone new", {"names": names()})


func report_raid(what: String, party_size: int) -> void:
	await until(func() -> bool: return raiders() == party_size and current().PartySize == party_size)
	# What is there besides the connection.
	report(what, {"party_size": current().PartySize, "screens": main.get_child_count() - 1})


func report_level(what: String, game: Node) -> void:
	var places := func(parent: String) -> Array:
		return game.get_node(parent).get_children().map(
				func(someone: Node2D) -> Array: return [someone.position.x, someone.position.y])
	report(what, {"raiders": places.call("Raiders"), "stalkers": places.call("TestRoom/Stalkers")})
