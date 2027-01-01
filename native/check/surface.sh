#!/usr/bin/env bash
# Does the C++ say the same as the browser game about what is at a place: the ground, pavements, steps, decks, tunnels, bridges, stations, roofs, walls, fences, how the roads of all pieces join and the ways through them? Round 23 spots of three worlds (needs node and g++; two minutes)
set -euo pipefail
cd "$(dirname "$0")/.."; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT; F="-std=c++20 -O2 -ffp-contract=off -w"
for f in cpp/src/{skeleton,town,parcels,ring,shapes,streets,ways,country,doors,inside,surface}.cpp cpp/third_party/ieee754.cc check/surface.cpp; do g++ $F -c $f -o "$T/$(echo $f | tr / _).o" & done; for j in $(jobs -p); do wait "$j"; done; g++ "$T"/*.o -pthread -o "$T/check-surface"
one() { local b="$T/$RANDOM$RANDOM.bin"; node --stack-size=4000 check/surface.mjs "$1" "$b" 1500 "${@:2}" > /dev/null && "$T/check-surface" "$1" "$b" && "$T/check-surface" "$1" "$b" 1 | tail -1; }   # (the second time with a limit of 1 MB on what is remembered of the land, so that it is given up and made anew all the time)
one harbor-falcon-42 -11225,-7193 -11986,-7620 -5353,622 -2450,2024 6360,4899 0,0 & A=$!; one harbor-falcon-42 -15466,14 -19592,-62703 60000,0 -10000,-45800 113797,124974 30000,0 & B=$!; one oak-7 -9594,-9612 10119,-11992 -4787,1659 1298,-1460 6165,5643 & C=$!; one alder-point-7 -11995,-9600 12009,-11990 -2597,-6354 6282,5698 6500,125235 90000,40000 & D=$!
bad=0; for j in $A $B $C $D; do wait $j || bad=1; done; exit $bad
