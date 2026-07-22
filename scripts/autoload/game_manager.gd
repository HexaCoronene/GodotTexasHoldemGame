extends Node

# Game Manager - Autoload Singleton
# Manages global game state and provides utility functions

enum GameState {
	MENU,
	PLAYING,
	PAUSED,
	GAME_OVER
}

var current_state: GameState = GameState.MENU
var score: int = 0
var high_score: int = 0

signal state_changed(new_state: GameState)
signal score_changed(new_score: int)

func _ready():
	print("GameManager initialized")

func change_state(new_state: GameState):
	if current_state != new_state:
		current_state = new_state
		state_changed.emit(new_state)
		print("Game state changed to: ", GameState.keys()[new_state])

func add_score(points: int):
	score += points
	if score > high_score:
		high_score = score
	score_changed.emit(score)

func reset_score():
	score = 0
	score_changed.emit(score)

func get_current_state() -> GameState:
	return current_state

func is_playing() -> bool:
	return current_state == GameState.PLAYING

func pause_game():
	if current_state == GameState.PLAYING:
		change_state(GameState.PAUSED)
		get_tree().paused = true

func resume_game():
	if current_state == GameState.PAUSED:
		change_state(GameState.PLAYING)
		get_tree().paused = false
