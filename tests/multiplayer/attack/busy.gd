extends "res://tests/multiplayer/attack/step.gd"

# The host has Full Hands, the guest is Downed and the onlooker revives the guest. Each of them Swings, gets into their
# state, and then tries to attack.

# Long enough that a state always begins while the Swing is under way.
const SWING_SECONDS := 1.5
# Longer than an early click waits.
const NOTHING_MAY_START_FOR := 0.3
# In reach of the guest's Raider, and of no one else's.
const REVIVER_FROM_GUEST := Vector2(40, 0)
const PORTABLE_IN_REACH := Vector2(0, 30)
# Any Enemy: what the contacts that nobody may see claim to have touched.
const DUMMY := "TestRoom/Dummies/InFront"

var looked_at := {}


func play_host() -> void:
	var portable: Node2D = probe.game.get_node("TestRoom/LightSources/Portable")
	var portable_was_at := portable.position
	portable.position = raider_of("me").position + PORTABLE_IN_REACH
	raider_of("onlooker").position = raider_of("guest").position + REVIVER_FROM_GUEST
	slow_down_swings()

	await until(func() -> bool: return not swings_of("guest").is_empty())
	while not raider_of("guest").IsDowned:
		raider_of("guest").TakeStrikeOnHost(Vector2.ZERO)

	await swing_for_all_to_see()
	await press_use()
	await until(func() -> bool: return not sword_of("me").visible)
	await try_to_attack()
	await press_use()
	await until(func() -> bool: return sword_of("me").visible)
	await attack_again()
	# For everyone, so that the next step finds it where it was.
	portable.rpc("MoveToGround", portable_was_at)


func play_guest() -> void:
	slow_down_swings()
	await swing_for_all_to_see()
	await until(func() -> bool: return raider_of("me").IsDowned)
	await try_to_attack()
	await until(func() -> bool: return not raider_of("me").IsDowned)
	await attack_again()


func play_onlooker() -> void:
	slow_down_swings()
	await until(func() -> bool: return raider_of("guest").IsDowned)
	await swing_for_all_to_see()
	Input.action_press("use")
	await until(func() -> bool: return raider_of("me").RevivesPlayerId != 0)
	await try_to_attack()
	await until(func() -> bool: return not raider_of("guest").IsDowned)
	Input.action_release("use")
	await attack_again()


# Else the others could hear of the state in the same frame as of the Swing, and never draw it.
func swing_for_all_to_see() -> void:
	await click()
	await seconds(0.3)


# The Swing from before is over at once, a click does nothing, and the Host refuses one that arrives anyway.
func try_to_attack() -> void:
	note("cut_short", sword_of("me").ShownSide == "")
	await click()
	# So that the others know of the state when what the Host passes on would arrive.
	await seconds(NOTHING_MAY_START_FOR)
	raider_of("me").rpc_id(1, "PassOnAttackOnHost", 0)
	raider_of("me").rpc_id(1, "PassOnContactOnHost", dummy())
	await seconds(NOTHING_MAY_START_FOR)


func attack_again() -> void:
	await seconds(NOTHING_MAY_START_FOR)
	await click()
	note("at_once", is_swinging("me"))
	await until(func() -> bool: return not is_swinging("me"))
	for part in probe.PARTS:
		sword_of(part).set("SwingSeconds", 0.2)


func slow_down_swings() -> void:
	for part in probe.PARTS:
		sword_of(part).set("SwingSeconds", SWING_SECONDS)
	get_tree().process_frame.connect(look_for_swings_of_the_busy)


# A Sword that is not drawn hides what arrives for it. So once another one is busy, this shows their Sword again, and
# whatever the Host passes on anyway shows up here.
func look_for_swings_of_the_busy() -> void:
	for part: String in probe.PARTS:
		if part == probe.part or not is_busy(part):
			continue
		if not looked_at.has(part):
			looked_at[part] = true
			# As if the Host had passed it on just before it knew: it must not bring the blade back.
			raider_of(part).call("ShowContact", dummy())
			if sword_of(part).ShownSide != "":
				note("late_contact_of_" + part, true)
			sword_of(part).visible = true
		if sword_of(part).ShownSide != "":
			note("refused_but_seen_of_" + part, true)


func is_busy(part: String) -> bool:
	match part:
		"host":
			return probe.game.get_node("TestRoom/LightSources/Portable").is_processing()
		"guest":
			return raider_of(part).IsDowned
		_:
			return raider_of(part).RevivesPlayerId != 0


func dummy() -> NodePath:
	return probe.game.get_node(DUMMY).get_path()


func press_use() -> void:
	Input.action_press("use")
	await frames(1)
	Input.action_release("use")
	await frames(1)
