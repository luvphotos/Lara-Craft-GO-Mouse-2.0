#!/bin/bash
# Mouse-move for Lara Croft GO - installer (macOS)
# Changes only your own copy of the game, and backs up the original file first.
cd "$(dirname "$0")" || exit 1
if [ "$(uname -m)" = "arm64" ]; then BIN="bin/lcgo-mouse-move-arm64"; else BIN="bin/lcgo-mouse-move-x64"; fi
"./$BIN" install
echo
read -n 1 -s -r -p "Press any key to close this window."
echo
