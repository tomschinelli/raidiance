extends RefCounted
# Holds back what the host answers a player who joins, until the probe lets the player take it. Make it before the
# answer comes, and keep it until then.

var _take: Callable
var _answer := []
var _on_held: Callable


func _init(multiplayer: MultiplayerAPI, on_held: Callable) -> void:
	_on_held = on_held
	_take = multiplayer.auth_callback
	multiplayer.auth_callback = _hold


func is_held() -> bool:
	return not _answer.is_empty()


func take() -> void:
	_take.callv(_answer)
	_answer = []


func _hold(from: int, answer: PackedByteArray) -> void:
	_answer = [from, answer]
	_on_held.call()
