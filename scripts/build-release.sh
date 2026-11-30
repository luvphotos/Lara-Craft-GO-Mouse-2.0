#!/usr/bin/env bash
# Maintainer script: builds the release downloads in dist/.
# Needs the .NET 8 SDK and a Steam copy of Lara Croft GO on this machine
# (its DLLs are used only as compile references; none of them are included in the output).
# Usage: scripts/build-release.sh [path to the game's Managed folder]
set -euo pipefail
cd "$(dirname "$0")/.."
VERSION=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/Patcher/Patcher.csproj)
rm -rf build dist && mkdir -p build dist

# 1. Find the game (via a plain build of the patcher) and build the add-on against it.
dotnet build src/Patcher -c Release -o build/locate --nologo -v quiet >/dev/null
MANAGED="${1:-$(dotnet build/locate/lcgo-mouse-move.dll locate)}"
dotnet build src/LaraMouse -c Release -p:GameManaged="$MANAGED" -o build/laramouse-bin --nologo -v quiet >/dev/null

# 2. Self-contained installers (no .NET needed by players), with the add-on built in.
publish() {
  dotnet publish src/Patcher -c Release -r "$1" --self-contained true \
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true \
    -p:PublishTrimmed=true -p:TrimMode=partial -p:DebugType=none \
    -o "build/publish-$1" --nologo -v quiet >/dev/null
}
for rid in osx-arm64 osx-x64 win-x64; do publish "$rid"; done

# 3. Assemble the downloads.
MAC="build/Mouse-move for Lara Croft GO"
mkdir -p "$MAC/bin"
cp release/macos/*.command "$MAC/"
cp build/publish-osx-arm64/lcgo-mouse-move "$MAC/bin/lcgo-mouse-move-arm64"
cp build/publish-osx-x64/lcgo-mouse-move "$MAC/bin/lcgo-mouse-move-x64"
cp LICENSE "$MAC/LICENSE.txt"; cp release/READ-ME-FIRST.txt "$MAC/"
(cd build && ditto -c -k --norsrc --noextattr --keepParent "Mouse-move for Lara Croft GO" "../dist/lcgo-mouse-move-v$VERSION-macos.zip")

WIN="build/win/Mouse-move for Lara Croft GO"
mkdir -p "$WIN/bin"
cp release/windows/*.bat "$WIN/"
cp build/publish-win-x64/lcgo-mouse-move.exe "$WIN/bin/"
cp LICENSE "$WIN/LICENSE.txt"; cp release/READ-ME-FIRST.txt "$WIN/"
(cd build/win && zip -qr "../../dist/lcgo-mouse-move-v$VERSION-windows.zip" "Mouse-move for Lara Croft GO")

(cd dist && shasum -a 256 *.zip > SHA256SUMS.txt)
ls -la dist
