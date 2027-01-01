#!/usr/bin/env bash
# Is what the C++ draws the browser game's, to the last bit: land, roads, buildings, bridges, overpasses, tunnels, tracks, parks, airports, as polygons ready for the graphics card? Round places of three worlds (needs node, g++ and godot/data/game.js: cd host && npm ci && node build.mjs; about three minutes)
set -euo pipefail
cd "$(dirname "$0")/.."; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT; F="-std=c++20 -O2 -ffp-contract=off -w"
for f in cpp/src/{skeleton,town,parcels,ring,shapes,streets,ways,country,doors,inside,surface,picture,houses,models}.cpp cpp/third_party/ieee754.cc check/picture.cpp; do g++ $F -c $f -o "$T/$(echo $f | tr / _).o" & done; for j in $(jobs -p); do wait "$j"; done; g++ "$T"/*.o -pthread -o "$T/check-picture"
one() { local b="$T/$RANDOM$RANDOM.bin"; node --stack-size=4000 check/picture.mjs "$1" "$b" "$2" > /dev/null && "$T/check-picture" "$1" "$b"; }; bad=0
for l in "harbor-falcon-42 -11225,-7193|harbor-falcon-42 0,0|oak-7 -9594,-9612" "alder-point-7 -11995,-9600|oak-7 1298,-1460|harbor-falcon-42 -19592,-62703" "harbor-falcon-42 5270,4287|harbor-falcon-42 5807,3996|alder-point-7 0,0"; do P=(); IFS='|' read -ra W <<< "$l"; for w in "${W[@]}"; do one $w & P+=($!); done; for j in "${P[@]}"; do wait "$j" || bad=1; done; done; exit $bad   # (one place a program, for it starts with the world round its first)
