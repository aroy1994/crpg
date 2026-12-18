@echo off
rem HH-15: start the game with its Unity log in a file of its own. Every start-up freeze seen so far (0.1.9 and
rem 0.1.10-s4) was a start in which Unity wrote and rotated Player.log itself; every start given -logFile worked.
if not exist "%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\Logs" mkdir "%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\Logs"
start "" "%~dp0Crpg.exe" -logFile "%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\Logs\unity-player.log" %*
