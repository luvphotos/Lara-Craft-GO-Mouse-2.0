#!/bin/bash
# Mouse-move for Lara Croft GO - uninstaller (macOS)
# Restores the game's original file and removes the add-on.
cd "$(dirname "$0")" || exit 1
if [ "$(uname -m)" = "arm64" ]; then BIN="bin/lcgo-mouse-move-arm64"; else BIN="bin/lcgo-mouse-move-x64"; fi
"./$BIN" uninstall
echo
read -n 1 -s -r -p "Press any key to close this window."
echo
