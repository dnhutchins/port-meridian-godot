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
cp -r compare build/port-meridian/compare   # (the browser's pictures, for --compare: not in the package)
# MUSIC=a folder: the radio's pieces, fetched into it if they aren't there yet (host/music.mjs). Without it the game has no radio
if [ -n "${MUSIC:-}" ]; then node host/music.mjs "$MUSIC"; mkdir -p build/port-meridian/data/music; cp "$MUSIC"/* build/port-meridian/data/music/; fi
V=$(grep -o 'config/version="[^"]*' godot/project.godot | cut -d'"' -f2); echo "$V ${GITHUB_SHA:-$(git rev-parse HEAD)}" | cut -c1-$((${#V} + 9)) > build/port-meridian/data/version.txt
sed "s/@VERSION@/$V/" release/HOW-TO-PLAY.txt > build/port-meridian/HOW-TO-PLAY.txt; cp release/add-to-menu.sh godot/icon.png build/port-meridian/; release/licences.sh build/port-meridian
rm -f build/*.tar.gz; tar -C build --exclude=port-meridian/compare --transform "s,^port-meridian,port-meridian-$V," -czf "build/port-meridian-$V-linux.tar.gz" port-meridian && ls -lh "build/port-meridian-$V-linux.tar.gz"
