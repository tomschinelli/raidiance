extends "res://tests/multiplayer/menu_player.gd"
# Plays one part in ending.py.

const PartyList := preload("res://tests/multiplayer/party_list.gd")
const NAMES := {"host": "Anna", "guest": "Ben", "slow": "Cleo", "newcomer": "Ben"}
const STRIKES_TO_BE_DOWNED := 3
const STANDSTILL := 1500
# Longer than the result shows, so that the end of the last Raid would show in the next.
const LONGER_THAN_RESULT := 6.0
const A_MOMENT := 1.0

# What the host answered the straggler, who takes it only once the Raid has a result.
var held_answer := []
var take_answer: Callable


# Connects only once the others have come as far as the part needs, because a launch option joins at once.
func before_start() -> void:
	match part:
		"launched_late":
			await marked("wiped_out")
		"launched_to_lobby":
			await marked("launched_guest_back")
		"launched_to_start":
			await marked("launched_to_lobby_there")


func play() -> void:
	if NAMES.has(part):
		await until(func() -> bool: return current().name == "MainMenu")
		current().get_node("Middle/Rows/Name").text = NAMES[part]
	match part:
		"launched_host":
			await play_launched_host()
		"launched_guest":
			await until(func() -> bool: return raiders() == 2)
			await report_result("wipe")
			await report_back()
			mark("launched_guest_back")
			await play_next_launched_raid()
		"launched_straggler":
			await play_launched_straggler()
		"launched_late":
			await refused_at_the_command_line()
		"launched_to_lobby":
			await until(func() -> bool: return names().size() == 3)
			await report_back()
			mark("launched_to_lobby_there")
			await play_next_launched_raid()
		"launched_to_start":
			await play_next_launched_raid()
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
	await marked("straggler_allowed")
	for raider in all_raiders():
		down(raider)
	await until(func() -> bool: return result() != "")
	mark("wiped_out")
	var most := [0]
	await report_result("wipe", func() -> void: most[0] = maxi(most[0], raiders()))
	report("most raiders", {"count": most[0]})
	await report_back()
	# Starts the next Raid in the same moment in which the second one is let in. The game listens first.
	multiplayer.peer_connected.connect(func(_id: int) -> void:
		if is_marked("launched_to_lobby_there"):
			button("Start").pressed.emit())
	await until(func() -> bool: return raiders() == 4)
	keep_stalkers_still()
	report("next raid", state())
	for other in ["launched_guest", "launched_to_lobby", "launched_to_start"]:
		await marked(other + "_in_next")


# The host starts it from the Lobby, and leaves once everyone is in it.
func play_next_launched_raid() -> void:
	await until(func() -> bool: return raiders() == 4)
	report("next raid", state())
	mark(part + "_in_next")
	await until(func() -> bool: return current().name == "MainMenu")
	report("host left", {"message": message()})


# The host allows this player to join while the Raid goes on, but the Raid has a result before they are in.
func play_launched_straggler() -> void:
	take_answer = multiplayer.auth_callback
	multiplayer.auth_callback = func(from: int, answer: PackedByteArray) -> void:
		held_answer = [from, answer]
		mark("straggler_allowed")
	await marked("wiped_out")
	take_answer.callv(held_answer)
	await refused_at_the_command_line()


# The game says why and stops by itself.
func refused_at_the_command_line() -> void:
	await until(func() -> bool: return false)


func play_host() -> void:
	await host_a_raid(1, 3)
	for other in ["guest", "slow"]:
		await marked(other + "_in_first")
	keep_stalkers_still()
	report_level("start of raid 1", current())
	report("fresh 1", state())
	var party := all_raiders()
	down(party[2])
	stalker().Hurt(stalker().HealthLeft / 2)
	await seconds(A_MOMENT)
	report("one downed", {"result": result()})
	press_key(KEY_F4)
	await until(func() -> bool: return result() != "")
	var stalker_health: float = stalker().HealthLeft
	var started_at: Vector2 = party[1].position
	mark("won")
	down(party[1])
	stalker().Hurt(stalker_health)
	await seconds(A_MOMENT)
	report("after the win", {"walked": party[1].position.distance_to(started_at), "downed": party[1].IsDowned,
			"health": party[1].HealthFraction, "stalker_unhurt": stalker().HealthLeft == stalker_health})
	await report_result("win")
	await report_back()
	mark("host_back")
	await until(func() -> bool: return names().size() == 4)
	for other in ["guest", "slow", "newcomer"]:
		await marked(other + "_in_lobby")
	await click("Start")
	await until(func() -> bool: return raiders() == 4)
	keep_stalkers_still()
	report_level("start of raid 2", current())
	report("fresh 2", state())
	await report_party_list()
	for other in ["guest", "newcomer"]:
		await marked(other + "_in_second")
	await marked("slow_still")

	# In one frame, so that the win and the wipe come in the same tick.
	for raider in all_raiders():
		down(raider)
	current().DefeatBoss()
	await until(func() -> bool: return result() != "")
	report("win and wipe", {"result": result(), "standing": standing()})
	button("BackToLobby").pressed.emit()
	report("left early", {"message": message()})
	button("Start").pressed.emit()
	await until(func() -> bool: return raiders() == 4)
	keep_stalkers_still()
	var third := current()
	await seconds(LONGER_THAN_RESULT)
	report("raid goes on", {"is_same": current() == third, "result": result()})
	for other in ["guest", "slow", "newcomer"]:
		await marked(other + "_in_third")

	for raider in all_raiders():
		down(raider)
	await until(func() -> bool: return result() != "")
	third.DefeatBoss()
	await seconds(A_MOMENT)
	report("win after wipe", {"result": result()})
	for other in ["guest", "slow", "newcomer"]:
		await marked(other + "_saw_wipe")
	press_escape()
	await click("Leave")
	await click("EndRaid")
	await until(func() -> bool: return current().name == "MainMenu")


func play_guest() -> void:
	await join_a_raid(1, 3)
	mark(part + "_in_first")
	await until(func() -> bool: return result() != "")
	Input.action_press("move_left")
	await report_result("win")
	Input.action_release("move_left")
	await report_back()
	await play_from_the_lobby()


func play_newcomer() -> void:
	await marked("won")
	await join()
	await until(func() -> bool: return current().name == "MainMenu" and message() != "")
	report("refused", {"message": message()})
	await marked("host_back")
	await join()
	await play_from_the_lobby()


func play_from_the_lobby() -> void:
	await until(func() -> bool: return names().size() == 4)
	mark(part + "_in_lobby")
	await until(func() -> bool: return raiders() == 4)
	report("fresh 2", state())
	await report_party_list()
	# Not the Raid itself, which is gone when it is asked for.
	var second := current().get_instance_id()
	mark(part + "_in_second")
	if part == "slow":
		# The result, the Lobby and the next Raid all reach this player at once.
		mark("slow_still")
		OS.delay_msec(STANDSTILL)
	await until(func() -> bool: return raiders() == 4 and current().get_instance_id() != second)
	report("fresh 3", state())
	mark(part + "_in_third")
	await until(func() -> bool: return result() != "")
	report("last result", {"result": result()})
	mark(part + "_saw_wipe")
	await until(func() -> bool: return current().name == "MainMenu")
	report("host left", {"message": message()})


# Reports what this player reads over the Level and for how long, once they are out of the Raid.
func report_result(what: String, watch := func() -> void: pass) -> void:
	await until(func() -> bool: return result() != "")
	var words := result()
	var since := Time.get_ticks_msec()
	while current().name == "Game":
		watch.call()
		await get_tree().process_frame
	report(what, {"result": words, "seconds": (Time.get_ticks_msec() - since) / 1000.0})


func result() -> String:
	if current().name != "Game":
		return ""
	var notice: CanvasLayer = current().get_node("RaidResultNotice")
	return notice.get_node("Words").text if notice.visible else ""


# Who this player is, and what they read about the others.
func report_party_list() -> void:
	await until(func() -> bool: return PartyList.read(current()).size() == 3)
	report("party list", {"own": [NAMES[part], PartyList.worn_by(own_raider())], "rows": PartyList.read(current())})


# What a Raid must not take over from the last one.
func state() -> Dictionary:
	return {"result": result(), "standing": standing(), "health": own_raider().HealthFraction,
			"stalker_health": stalker().HealthLeft, "screens": main.get_child_count() - 1}


func standing() -> int:
	return all_raiders().filter(func(raider: Node) -> bool: return not raider.IsDowned).size()


func all_raiders() -> Array[Node]:
	return current().get_node("Raiders").get_children()


func stalker() -> Node:
	return current().get_node("TestRoom/Stalkers").get_child(0)


# For the host only.
func down(raider: Node) -> void:
	for strike in STRIKES_TO_BE_DOWNED:
		raider.TakeStrike(raider.position + Vector2.LEFT)
