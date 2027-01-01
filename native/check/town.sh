#!/usr/bin/env bash
# Are the C++ towns the browser game's, to the last bit? Cities, towns, airfields and villages of three worlds, big metros among them (needs node and g++; about two minutes)
set -euo pipefail
cd "$(dirname "$0")/.."; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT; F="-std=c++20 -O2 -ffp-contract=off -w"
for f in cpp/src/skeleton.cpp cpp/src/town.cpp cpp/src/parcels.cpp cpp/src/ring.cpp cpp/src/shapes.cpp cpp/src/streets.cpp cpp/src/ways.cpp cpp/third_party/ieee754.cc check/town.cpp; do g++ $F -c $f -o "$T/$(echo $f | tr / _).o" & done; for j in $(jobs -p); do wait "$j"; done; g++ "$T"/*.o -o "$T/check-town"
one() { node --stack-size=4000 check/town.mjs "$1" "$T/$1.bin" "${@:2}" > /dev/null && "$T/check-town" "$1" "$T/$1.bin" | grep -v "^C++"; }
one harbor-falcon-42 0,0 1,0 2,0 -5,-5 -2,1 0,-3 2,3 4,0 -5,-4 -4,0 -5,-3 -4,1 -4,-2 -3,4 -2,-3 -5,1 -3,-4 & A=$!; one alder-point-7 0,0 0,8 -5,-5 -4,0 -5,-3 -5,1 -5,-2 -5,5 -5,-1 -4,-5 -5,0 -5,4  & B=$!; one oak-7 0,0 -7,5 -5,-5 -2,2 -5,-4 -5,-2 -5,-3 -4,-2 -5,-1 -5,1 -5,3 -4,5  & C=$!; bad=0; for j in $A $B $C; do wait $j || bad=1; done; exit $bad
