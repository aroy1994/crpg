@echo off
rem HH-15: starts the game from a script, like "Chronicles of Tellune.exe" does. Crpg.exe started straight from a
rem Windows shortcut freezes in Unity's input start-up (Tools/Launcher/CrpgLauncher.cs explains why); a start from a
rem script or the launcher never does. The Unity log goes to a file of its own beside the game's own logs.
if not exist "%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\Logs" mkdir "%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\Logs"
start "" "%~dp0Crpg.exe" -logFile "%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\Logs\unity-player.log" %*
