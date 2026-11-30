@echo off
REM Mouse-move for Lara Croft GO - installer (Windows)
REM Changes only your own copy of the game, and backs up the original file first.
title Mouse-move for Lara Croft GO - Install
cd /d "%~dp0"
"bin\lcgo-mouse-move.exe" install
echo.
pause
