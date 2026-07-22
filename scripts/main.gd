extends Node2D

# Main scene script
# This is the entry point of your game

func _ready():
	print("Game started!")
	GameManager.change_state(GameManager.GameState.PLAYING)

func _process(delta):
	pass

func _input(event):
	if event.is_action_pressed("ui_cancel"):
		get_tree().quit()
