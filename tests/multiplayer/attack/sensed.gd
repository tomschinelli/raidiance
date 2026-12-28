extends "res://tests/multiplayer/attack/step.gd"

# Behind the lower half of the divider, so that only the noise can tell it where the onlooker is.
const STALKER_AT := Vector2(1000, 560)


func play_host() -> void:
	var stalker: Node2D = probe.game.get_node("TestRoom/Stalkers/SouthEast")
	var view: Node = probe.game.get_node("LevelOverseerView")
	var stood_at := stalker.position
	stalker.position = STALKER_AT
	stalker.set_physics_process(true)
	# It only Senses once it has decided something.
	await until("the Stalker to decide something", func() -> bool: return stalker.State != "")
	await until_everyone("be ready for the Swing")
	await until("the onlooker to Swing", func() -> bool: return swings_of("onlooker").size() == 1)
	var at := raider_of("onlooker").position
	note("sensed", view.Describe(stalker).contains("Sighting at %.0f, %.0f" % [at.x, at.y]))
	stalker.set_physics_process(false)
	stalker.position = stood_at


func play_guest() -> void:
	await until_everyone("be ready for the Swing")


func play_onlooker() -> void:
	await until_everyone("be ready for the Swing")
	await swing()
