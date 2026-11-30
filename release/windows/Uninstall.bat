@echo off
REM Mouse-move for Lara Croft GO - uninstaller (Windows)
REM Restores the game's original file and removes the add-on.
title Mouse-move for Lara Croft GO - Uninstall
cd /d "%~dp0"
"bin\lcgo-mouse-move.exe" uninstall
echo.
pause
