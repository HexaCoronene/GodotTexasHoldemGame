extends Node

# Audio Manager - Autoload Singleton
# Manages all game audio (music and sound effects)

@onready var music_player: AudioStreamPlayer = AudioStreamPlayer.new()
@onready var sfx_player: AudioStreamPlayer = AudioStreamPlayer.new()

var music_volume: float = 1.0
var sfx_volume: float = 1.0
var master_volume: float = 1.0

func _ready():
	add_child(music_player)
	add_child(sfx_player)
	music_player.bus = "Music"
	sfx_player.bus = "SFX"
	print("AudioManager initialized")

func play_music(stream: AudioStream, loop: bool = true):
	if stream:
		music_player.stream = stream
		music_player.stream.loop = loop
		music_player.play()

func stop_music():
	music_player.stop()

func play_sfx(stream: AudioStream):
	if stream:
		# Create a temporary player for overlapping sounds
		var temp_player = AudioStreamPlayer.new()
		temp_player.stream = stream
		temp_player.bus = "SFX"
		temp_player.volume_db = linear_to_db(sfx_volume * master_volume)
		add_child(temp_player)
		temp_player.play()
		temp_player.finished.connect(func(): temp_player.queue_free())

func set_master_volume(volume: float):
	master_volume = clamp(volume, 0.0, 1.0)
	AudioServer.set_bus_volume_db(0, linear_to_db(master_volume))

func set_music_volume(volume: float):
	music_volume = clamp(volume, 0.0, 1.0)
	var music_bus = AudioServer.get_bus_index("Music")
	if music_bus != -1:
		AudioServer.set_bus_volume_db(music_bus, linear_to_db(music_volume * master_volume))

func set_sfx_volume(volume: float):
	sfx_volume = clamp(volume, 0.0, 1.0)
	var sfx_bus = AudioServer.get_bus_index("SFX")
	if sfx_bus != -1:
		AudioServer.set_bus_volume_db(sfx_bus, linear_to_db(sfx_volume * master_volume))

func toggle_mute() -> bool:
	var is_muted = AudioServer.is_bus_mute(0)
	AudioServer.set_bus_mute(0, !is_muted)
	return !is_muted
