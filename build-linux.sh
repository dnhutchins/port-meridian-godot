#!/usr/bin/env bash
# Makes build/port-meridian/ (the game for Linux, x86-64; nothing else has to be installed to run it) and a .tar.gz of it.
# Needs Node 22, the .NET SDK 10, and Godot 4.8 .NET with its export templates: GODOT=/path/to/godot ./build-linux.sh
set -euo pipefail
cd "$(dirname "$0")"; GODOT="${GODOT:-godot}"
node host/check-copy.mjs
(cd host && npm ci --no-audit --no-fund && node build.mjs)
rm -rf build/port-meridian && mkdir -p build/port-meridian
(cd godot && dotnet build -v q PortMeridian.csproj)
"$GODOT" --headless --path godot --import
"$GODOT" --headless --path godot --export-release Linux ../build/port-meridian/port-meridian.x86_64
test -x build/port-meridian/port-meridian.x86_64 && ls build/port-meridian/data_PortMeridian_*/PortMeridian.dll build/port-meridian/data_PortMeridian_*/ClearScriptV8.linux-x64.so   # (Godot reports a failed C# build as a warning only)
cp -r godot/data build/port-meridian/data && rm -f build/port-meridian/data/.gdignore
cp -r compare build/port-meridian/compare
cp game/apps/client/public/models/CREDITS.md build/port-meridian/MODEL-CREDITS.md 2>/dev/null || true
cp game/SOUNDTRACK_LICENSES.md build/port-meridian/MUSIC-LICENSES.md; cp godot/fonts/LICENSES.txt build/port-meridian/FONT-LICENSES.txt
# MUSIC=a folder: the radio's pieces, fetched into it if they aren't there yet (host/music.mjs). Without it the game has no radio
if [ -n "${MUSIC:-}" ]; then node host/music.mjs "$MUSIC"; mkdir -p build/port-meridian/data/music; cp "$MUSIC"/* build/port-meridian/data/music/; fi
tar -C build -czf build/port-meridian-linux.tar.gz port-meridian && ls -lh build/port-meridian-linux.tar.gz
