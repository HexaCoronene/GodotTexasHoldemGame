@echo off
REM Launch two Godot instances for local multiplayer testing
start "" "D:/Tools/Godot/Godot_v4.7.1-stable_mono_win64/Godot_v4.7.1-stable_mono_win64.exe" --path "D:\Edward\project\GodotTexasHoldemGame"
timeout /t 3 /nobreak >nul
start "" "D:/Tools/Godot/Godot_v4.7.1-stable_mono_win64/Godot_v4.7.1-stable_mono_win64.exe" --path "D:\Edward\project\GodotTexasHoldemGame"
echo Two windows opened.
echo In window 1: click [Host Game], configure seats.
echo In window 2: keep 127.0.0.1, click [Join].
echo Both: click [Start Game] on Host window.
pause
